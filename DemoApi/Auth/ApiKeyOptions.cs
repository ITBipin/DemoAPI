using System.ComponentModel.DataAnnotations;

namespace DemoApi.Auth;

public class ApiKeyOptions
{
    public const string SectionName = "Authentication";

    [Required]
    public string HeaderName { get; set; } = "X-Api-Key";

    [MinLength(1, ErrorMessage = "At least one API key must be configured under Authentication:ValidKeys.")]
    public string[] ValidKeys { get; set; } = [];
}
