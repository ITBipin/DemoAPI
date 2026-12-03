using DemoApi.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DemoApi.Controllers;

[ApiController]
public class SystemController(
    IHostEnvironment environment,
    IConfiguration configuration,
    IOptionsMonitor<ApiKeyOptions> authOptions) : ControllerBase
{
    [HttpGet("/environment")]
    public IActionResult GetEnvironment()
    {
        var swaggerEnabled = configuration.GetValue<bool?>("Swagger:Enabled") ?? environment.IsDevelopment();

        return Ok(new
        {
            environment = environment.EnvironmentName,
            swaggerEnabled
        });
    }

    [HttpGet("/auth/config")]
    public IActionResult GetAuthConfig()
    {
        var options = authOptions.CurrentValue;

        return Ok(new
        {
            headerName = options.HeaderName,
            keysConfigured = options.ValidKeys.Length
        });
    }
}
