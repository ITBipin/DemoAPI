using DemoApi.Auth;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DemoApi.Swagger;

public class ConfigureSwaggerOptions(IOptions<ApiKeyOptions> authOptions) : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions options)
    {
        var headerName = authOptions.Value.HeaderName;

        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "DemoApi",
            Version = "v1"
        });

        options.AddSecurityDefinition(ApiKeyAuthHandler.SchemeName, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            Name = headerName,
            In = ParameterLocation.Header,
            Description = $"Enter your key for the {headerName} header."
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            { new OpenApiSecuritySchemeReference(ApiKeyAuthHandler.SchemeName, document), [] }
        });
    }
}
