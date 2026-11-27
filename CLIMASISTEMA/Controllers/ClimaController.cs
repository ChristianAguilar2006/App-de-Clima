using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;
using CLIMASISTEMA.Models;
using Newtonsoft.Json;

namespace CLIMASISTEMA.Controllers
{
    public class ClimaController : Controller
    {
        private const string UrlGeocodificacion = "https://geocoding-api.open-meteo.com/v1/";

        private static readonly RegionInfo[] PaisesDisponibles = CultureInfo
            .GetCultures(CultureTypes.SpecificCultures)
            .Select(cultura => new RegionInfo(cultura.Name))
            .Where(region => region.TwoLetterISORegionName.Length == 2)
            .GroupBy(region => region.TwoLetterISORegionName)
            .Select(grupo => grupo.First())
            .OrderBy(region => region.DisplayName)
            .ToArray();

        private static readonly HttpClient Cliente = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        [HttpGet]
        public async Task<ActionResult> Index(string pais = null, string q = null, int? id = null)
        {
            var vm = new ClimaViewModel
            {
                Pais = pais?.Trim().ToUpperInvariant(),
                Paises = PaisesDisponibles,
                Busqueda = q?.Trim()
            };

            if (string.IsNullOrEmpty(vm.Busqueda) && !id.HasValue)
                return View(vm);

            if ((vm.Pais != null || !id.HasValue) && !EsPaisValido(vm.Pais))
            {
                vm.Error = "Selecciona un pais.";
                return View(vm);
            }

            try
            {
                Ciudad ciudad;
                if (id.HasValue)
                {
                    string urlCiudad = UrlGeocodificacion + "get?id="
                        + id.Value.ToString(CultureInfo.InvariantCulture) + "&language=es";
                    ciudad = await ObtenerJsonAsync<Ciudad>(urlCiudad);
                }
                else
                {
                    string nombre = vm.Busqueda.Split(',')[0].Trim();
                    vm.Ciudades = await BuscarCiudadesAsync(vm.Pais, nombre);
                    if (vm.Ciudades.Count == 0)
                    {
                        vm.Error = "No se encontraron ciudades con ese nombre en el pais.";
                        return View(vm);
                    }

                    var comparador = CultureInfo.InvariantCulture.CompareInfo;
                    const CompareOptions opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
                    var coincidencias = vm.Ciudades.Where(c =>
                        comparador.Compare(c.Nombre, vm.Busqueda, opciones) == 0
                        || comparador.Compare(c.Etiqueta, vm.Busqueda, opciones) == 0).Take(2).ToList();

                    if (vm.Ciudades.Count == 1)
                        ciudad = vm.Ciudades[0];
                    else
                        ciudad = coincidencias.Count == 1 ? coincidencias[0] : null;
                }

                if (ciudad == null || !EsPaisValido(ciudad.CodigoPais)
                    || (vm.Pais != null && ciudad.CodigoPais != vm.Pais))
                {
                    vm.Error = "Selecciona una ciudad de las sugerencias del pais.";
                    return View(vm);
                }

                vm.CiudadSeleccionada = ciudad;
                vm.Pais = ciudad.CodigoPais;
                vm.Busqueda = ciudad.Etiqueta;

                string urlClima = string.Format(
                    CultureInfo.InvariantCulture,
                    "https://api.open-meteo.com/v1/forecast?latitude={0}&longitude={1}"
                    + "&current=temperature_2m,relative_humidity_2m,wind_speed_10m"
                    + "&daily=temperature_2m_min,temperature_2m_max,precipitation_probability_max"
                    + "&timezone=auto&forecast_days=5",
                    ciudad.Latitud,
                    ciudad.Longitud);

                vm.Clima = await ObtenerJsonAsync<RespuestaClima>(urlClima);

                if (vm.Clima?.Actual == null || vm.Clima.Diario == null)
                    vm.Error = "Open-Meteo no devolvio los datos del clima completos.";
            }
            catch (HttpRequestException)
            {
                vm.Error = "No se pudo consultar Open-Meteo.";
            }
            catch (TaskCanceledException)
            {
                vm.Error = "La consulta tardo demasiado. Intenta de nuevo.";
            }
            catch (JsonException)
            {
                vm.Error = "No se pudo leer la respuesta de Open-Meteo.";
            }

            return View(vm);
        }

        [HttpGet]
        public async Task<ActionResult> Ciudades(string pais, string q)
        {
            pais = pais?.Trim().ToUpperInvariant();
            q = q?.Trim();

            if (!EsPaisValido(pais) || string.IsNullOrEmpty(q) || q.Length < 2)
                return Json(Array.Empty<object>(), JsonRequestBehavior.AllowGet);

            try
            {
                var ciudades = await BuscarCiudadesAsync(pais, q);
                return Json(ciudades.Select(c => new { c.Id, c.Etiqueta }), JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException)
            {
                return new HttpStatusCodeResult(503);
            }
        }

        private static bool EsPaisValido(string pais)
        {
            return PaisesDisponibles.Any(region => region.TwoLetterISORegionName == pais);
        }

        private static async Task<List<Ciudad>> BuscarCiudadesAsync(string pais, string nombre)
        {
            string url = UrlGeocodificacion + "search?name=" + Uri.EscapeDataString(nombre)
                + "&count=5&language=es&countryCode=" + pais;
            var busqueda = await ObtenerJsonAsync<BusquedaCiudades>(url);
            return busqueda?.Resultados?.Where(c => c.CodigoPais == pais).ToList() ?? new List<Ciudad>();
        }

        private static async Task<T> ObtenerJsonAsync<T>(string url)
        {
            using (var respuesta = await Cliente.GetAsync(url))
            {
                respuesta.EnsureSuccessStatusCode();
                string json = await respuesta.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<T>(json);
            }
        }
    }
}
