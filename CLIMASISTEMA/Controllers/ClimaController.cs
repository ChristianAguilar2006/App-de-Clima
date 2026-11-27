using System;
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
        private static readonly HttpClient Cliente = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        [HttpGet]
        public async Task<ActionResult> Index(string q = null, int? id = null)
        {
            var vm = new ClimaViewModel { Busqueda = q?.Trim() };

            if (string.IsNullOrEmpty(vm.Busqueda))
                return View(vm);

            try
            {
                string urlCiudades = "https://geocoding-api.open-meteo.com/v1/search?name="
                    + Uri.EscapeDataString(vm.Busqueda)
                    + "&count=5&language=es";

                var busqueda = await ObtenerJsonAsync<BusquedaCiudades>(urlCiudades);

                if (busqueda?.Resultados != null)
                    vm.Ciudades = busqueda.Resultados;

                if (vm.Ciudades.Count == 0)
                {
                    vm.Error = "No se encontraron ciudades con ese nombre.";
                    return View(vm);
                }

                if (!id.HasValue)
                    return View(vm);

                vm.CiudadSeleccionada = vm.Ciudades.FirstOrDefault(c => c.Id == id.Value);

                if (vm.CiudadSeleccionada == null)
                {
                    vm.Error = "Selecciona una ciudad de la lista.";
                    return View(vm);
                }

                string urlClima = string.Format(
                    CultureInfo.InvariantCulture,
                    "https://api.open-meteo.com/v1/forecast?latitude={0}&longitude={1}"
                    + "&current=temperature_2m,relative_humidity_2m,wind_speed_10m"
                    + "&daily=temperature_2m_min,temperature_2m_max,precipitation_probability_max"
                    + "&timezone=auto&forecast_days=5",
                    vm.CiudadSeleccionada.Latitud,
                    vm.CiudadSeleccionada.Longitud);

                vm.Clima = await ObtenerJsonAsync<RespuestaClima>(urlClima);

                if (vm.Clima?.Actual == null || vm.Clima.Diario == null)
                    vm.Error = "Open-Meteo no devolvió los datos del clima completos.";
            }
            catch (HttpRequestException)
            {
                vm.Error = "No se pudo consultar Open-Meteo.";
            }
            catch (TaskCanceledException)
            {
                vm.Error = "La consulta tardó demasiado. Intenta de nuevo.";
            }
            catch (JsonException)
            {
                vm.Error = "No se pudo leer la respuesta de Open-Meteo.";
            }

            return View(vm);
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
