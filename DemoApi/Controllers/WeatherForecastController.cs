using System.ComponentModel.DataAnnotations;
using DemoApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace DemoApi.Controllers;

[ApiController]
[Route("[controller]")]
public class WeatherForecastController : ControllerBase
{
    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild",
        "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    [HttpGet]
    public ActionResult<IEnumerable<WeatherForecast>> Get([FromQuery, Range(1, 14)] int days = 5)
    {
        var today = DateTime.Today;
        var forecasts = Enumerable.Range(1, days)
            .Select(offset => new WeatherForecast(
                DateOnly.FromDateTime(today.AddDays(offset)),
                Random.Shared.Next(-20, 55),
                Summaries[Random.Shared.Next(Summaries.Length)]))
            .ToArray();

        return Ok(forecasts);
    }
}
