using Microsoft.AspNetCore.Mvc;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private static readonly string[] Summaries =
        [
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        ];

        private static readonly PageSorting<WeatherForecast> ForecastSorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["date"] = x => x.Date,
                ["temperatureC"] = x => x.TemperatureC,
                ["temperatureF"] = x => x.TemperatureF,
                ["summary"] = x => x.Summary,
            },
            x => x.Date);

        [HttpGet]
        public ActionResult<WeatherForecastPaginationResponse> Get([FromQuery] PageQuery pageQuery)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            // Keep the generated sample stable across page requests made on the same day.
            var random = new Random(today.DayNumber);
            var forecasts = Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = today.AddDays(index),
                TemperatureC = random.Next(-20, 55),
                Summary = Summaries[random.Next(Summaries.Length)]
            })
            .ToArray();

            var (items, count) = ForecastSorting.Read(forecasts, pageQuery, "date");
            var response = new WeatherForecastPaginationResponse { WeatherForecasts = items };
            response.SetPage(pageQuery, count);
            return Ok(response);
        }
    }
}
