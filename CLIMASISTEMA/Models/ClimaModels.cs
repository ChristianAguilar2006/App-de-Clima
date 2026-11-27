using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;

namespace CLIMASISTEMA.Models
{
    public class BusquedaCiudades
    {
        [JsonProperty("results")]
        public List<Ciudad> Resultados { get; set; }
    }

    public class Ciudad
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Nombre { get; set; }

        [JsonProperty("country")]
        public string Pais { get; set; }

        [JsonProperty("country_code")]
        public string CodigoPais { get; set; }

        [JsonProperty("admin1")]
        public string Region { get; set; }

        [JsonProperty("admin2")]
        public string Distrito { get; set; }

        [JsonProperty("latitude")]
        public double Latitud { get; set; }

        [JsonProperty("longitude")]
        public double Longitud { get; set; }

        [JsonIgnore]
        public string Etiqueta
        {
            get
            {
                return string.Join(", ", new[] { Nombre, Distrito, Region }
                    .Where(texto => !string.IsNullOrWhiteSpace(texto)).Distinct());
            }
        }
    }

    public class RespuestaClima
    {
        [JsonProperty("current")]
        public ClimaActual Actual { get; set; }

        [JsonProperty("daily")]
        public PronosticoDiario Diario { get; set; }
    }

    public class ClimaActual
    {
        [JsonProperty("temperature_2m")]
        public double? Temperatura { get; set; }

        [JsonProperty("relative_humidity_2m")]
        public int? Humedad { get; set; }

        [JsonProperty("wind_speed_10m")]
        public double? VelocidadViento { get; set; }
    }

    public class PronosticoDiario
    {
        [JsonProperty("time")]
        public List<string> Fechas { get; set; }

        [JsonProperty("temperature_2m_min")]
        public List<double?> TemperaturasMinimas { get; set; }

        [JsonProperty("temperature_2m_max")]
        public List<double?> TemperaturasMaximas { get; set; }

        [JsonProperty("precipitation_probability_max")]
        public List<int?> ProbabilidadesPrecipitacion { get; set; }
    }

    public class ClimaViewModel
    {
        public string Pais { get; set; }
        public IEnumerable<RegionInfo> Paises { get; set; }
        public string Busqueda { get; set; }
        public List<Ciudad> Ciudades { get; set; } = new List<Ciudad>();
        public Ciudad CiudadSeleccionada { get; set; }
        public RespuestaClima Clima { get; set; }
        public string Error { get; set; }
    }
}
