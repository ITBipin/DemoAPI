using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using DemoApi.Middleware;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace DemoApi.Auth;

public class ApiKeyAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> schemeOptions,
    IOptionsMonitor<ApiKeyOptions> apiKeyOptions,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(schemeOptions, logger, encoder)
{
    public const string SchemeName = "ApiKey";

    private string? _failureReason;

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var settings = apiKeyOptions.CurrentValue;

        if (!Request.Headers.TryGetValue(settings.HeaderName, out var headerValues))
        {
            _failureReason = $"Missing '{settings.HeaderName}' header.";
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var providedKey = headerValues.ToString().Trim();
        if (string.IsNullOrEmpty(providedKey))
        {
            _failureReason = $"Header '{settings.HeaderName}' cannot be empty.";
            return Task.FromResult(AuthenticateResult.Fail(_failureReason));
        }

        if (!IsValidKey(providedKey, settings.ValidKeys))
        {
            Logger.LogWarning("Rejected invalid API key for {Method} {Path}", Request.Method, Request.Path);
            _failureReason = "Invalid API key.";
            return Task.FromResult(AuthenticateResult.Fail(_failureReason));
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "api-client")], SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers[HeaderNames.WWWAuthenticate] = SchemeName;
        Context.Items[ErrorHandlingMiddleware.ErrorDetailItemKey] = _failureReason ?? "A valid API key is required.";
        return Task.CompletedTask;
    }

    private static bool IsValidKey(string candidate, string[] validKeys)
    {
        var candidateHash = SHA256.HashData(Encoding.UTF8.GetBytes(candidate));
        var matched = false;

        foreach (var key in validKeys)
        {
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
            matched |= CryptographicOperations.FixedTimeEquals(candidateHash, expectedHash);
        }

        return matched;
    }
}
