using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using StavSpendingTracker.Domain.Contracts;

namespace StavSpendingTracker.UI.Services;

/// <summary>Typed wrapper over the spending API.</summary>
public class ApiClient(HttpClient http, JsonSerializerOptions json)
{
    // ---- Settings ----
    public Task<UserSettingsDto> GetSettingsAsync() => Get<UserSettingsDto>("api/settings");
    public Task<UserSettingsDto> SaveSettingsAsync(UserSettingsDto s) => Send<UserSettingsDto>(HttpMethod.Put, "api/settings", s);

    // ---- Categories ----
    public Task<List<CategoryDto>> GetCategoriesAsync() => Get<List<CategoryDto>>("api/categories");
    public Task<CategoryDto> CreateCategoryAsync(SaveCategoryRequest r) => Send<CategoryDto>(HttpMethod.Post, "api/categories", r);
    public Task<CategoryDto> UpdateCategoryAsync(Guid id, SaveCategoryRequest r) => Send<CategoryDto>(HttpMethod.Put, $"api/categories/{id}", r);

    /// <returns>True if deleted, false if it was in use and got archived instead.</returns>
    public async Task<bool> DeleteCategoryAsync(Guid id)
    {
        var result = await Send<CategoryDeleteResult>(HttpMethod.Delete, $"api/categories/{id}", null);
        return result.Deleted;
    }

    private record CategoryDeleteResult(bool Deleted, bool Archived);

    // ---- Pay periods ----
    public async Task<PayPeriodSummaryDto?> GetCurrentPeriodAsync()
    {
        var response = await http.GetAsync("api/periods/current");
        await EnsureSuccess(response);
        return response.StatusCode == HttpStatusCode.NoContent
            ? null
            : await response.Content.ReadFromJsonAsync<PayPeriodSummaryDto>(json);
    }

    public Task<PayPeriodSummaryDto> GetPeriodAsync(Guid id) => Get<PayPeriodSummaryDto>($"api/periods/{id}");

    public Task<List<PayPeriodSummaryDto>> GetHistoryAsync(PeriodHistoryQuery q)
    {
        var url = $"api/periods?sortBy={q.SortBy}&descending={q.Descending}";
        if (q.CategoryId is not null) url += $"&categoryId={q.CategoryId}";
        if (q.Year is not null) url += $"&year={q.Year}";
        return Get<List<PayPeriodSummaryDto>>(url);
    }

    public Task<PayPeriodSummaryDto> CreatePeriodAsync(SavePayPeriodRequest r) => Send<PayPeriodSummaryDto>(HttpMethod.Post, "api/periods", r);
    public Task<PayPeriodSummaryDto> UpdatePeriodAsync(Guid id, SavePayPeriodRequest r) => Send<PayPeriodSummaryDto>(HttpMethod.Put, $"api/periods/{id}", r);
    public Task DeletePeriodAsync(Guid id) => SendNoContent(HttpMethod.Delete, $"api/periods/{id}");

    // ---- Expenses ----
    public Task<List<ExpenseDto>> GetExpensesAsync(Guid periodId, ExpenseQuery q)
    {
        var parts = new List<string> { $"sortBy={q.SortBy}", $"descending={q.Descending}" };
        if (!string.IsNullOrWhiteSpace(q.Search)) parts.Add($"search={Uri.EscapeDataString(q.Search)}");
        if (q.MinAmount is not null) parts.Add($"minAmount={q.MinAmount.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        if (q.MaxAmount is not null) parts.Add($"maxAmount={q.MaxAmount.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        foreach (var id in q.CategoryIds ?? []) parts.Add($"categoryIds={id}");
        return Get<List<ExpenseDto>>($"api/periods/{periodId}/expenses?{string.Join('&', parts)}");
    }

    public Task<ExpenseDto> AddExpenseAsync(SaveExpenseRequest r) => Send<ExpenseDto>(HttpMethod.Post, "api/expenses", r);
    public Task<ExpenseDto> UpdateExpenseAsync(Guid id, SaveExpenseRequest r) => Send<ExpenseDto>(HttpMethod.Put, $"api/expenses/{id}", r);
    public Task DeleteExpenseAsync(Guid id) => SendNoContent(HttpMethod.Delete, $"api/expenses/{id}");

    // ---- Plumbing ----
    private async Task<T> Get<T>(string url)
    {
        var response = await http.GetAsync(url);
        await EnsureSuccess(response);
        return (await response.Content.ReadFromJsonAsync<T>(json))!;
    }

    private async Task<T> Send<T>(HttpMethod method, string url, object? body)
    {
        var response = await http.SendAsync(Build(method, url, body));
        await EnsureSuccess(response);
        return (await response.Content.ReadFromJsonAsync<T>(json))!;
    }

    private async Task SendNoContent(HttpMethod method, string url)
    {
        var response = await http.SendAsync(Build(method, url, null));
        await EnsureSuccess(response);
    }

    private HttpRequestMessage Build(HttpMethod method, string url, object? body) =>
        new(method, url) { Content = body is null ? null : JsonContent.Create(body, body.GetType(), options: json) };

    private static async Task EnsureSuccess(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiException("Your session has expired. Please sign in again.");
        throw new ApiException(await HttpErrors.ReadMessageAsync(response));
    }
}
