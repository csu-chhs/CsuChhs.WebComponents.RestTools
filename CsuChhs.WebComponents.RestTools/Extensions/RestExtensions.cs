using System.Text.Json;
using CsuChhs.Utils.Utilities;

namespace CsuChhs.WebComponents.RestTools.Extensions;

public static class RestExtensions
{
    // Cache the options. Creating new JsonSerializerOptions on every call is slow.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Given response.Content it attempts to deserialize into
    /// the ProblemDetails object.
    /// </summary>
    /// <param name="content">Raw JSON response content.</param>
    /// <returns>The problem details, or null if the content is empty or not valid problem details JSON.</returns>
    public static CustomProblemDetails? ToProblemDetails(this string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        try
        {
            return JsonSerializer.Deserialize<CustomProblemDetails>(content, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}