using System.Net.Http.Json;
using System.Text.Json;

namespace StavSpendingTracker.UI.Services;

internal static class HttpErrors
{
    /// <summary>Pulls a readable message out of a ProblemDetails / ValidationProblem response.</summary>
    public static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var doc = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (doc.ValueKind == JsonValueKind.Object)
            {
                if (doc.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                {
                    var messages = errors.EnumerateObject()
                        .SelectMany(p => p.Value.EnumerateArray().Select(v => v.GetString()))
                        .Where(m => !string.IsNullOrWhiteSpace(m));
                    var joined = string.Join(" ", messages);
                    if (joined.Length > 0)
                        return joined;
                }
                if (doc.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } t)
                    return t;
            }
        }
        catch (JsonException)
        {
            // Not JSON - fall through.
        }
        return $"Request failed ({(int)response.StatusCode} {response.ReasonPhrase}).";
    }
}
