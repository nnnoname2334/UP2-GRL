using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PR3_WPF.Models;

namespace PR3_WPF.Services;

public sealed partial class ApiClient
{
    // Адрес взят из launchSettings.json API-проекта.
    // Если порт API изменится, поменяй его здесь.
    private readonly HttpClient _httpClient = new()
    {
        BaseAddress = new Uri("https://localhost:7186/")
    };

    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public string? AccessToken { get; private set; }
    public CurrentUserDto? CurrentUser { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);

    public async Task<List<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await SendAsync<List<CategoryDto>>(
            HttpMethod.Get, "api/Categories", requiresAuth: false, cancellationToken: cancellationToken);
    }

    public async Task<List<ClotheListDto>> GetClothesAsync(
        string? search = null,
        int? categoryId = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();

        if (!string.IsNullOrWhiteSpace(search))
            query.Add("search=" + Uri.EscapeDataString(search.Trim()));

        if (categoryId.HasValue)
            query.Add("categoryId=" + categoryId.Value.ToString(CultureInfo.InvariantCulture));

        if (minPrice.HasValue)
            query.Add("minPrice=" + minPrice.Value.ToString(CultureInfo.InvariantCulture));

        if (maxPrice.HasValue)
            query.Add("maxPrice=" + maxPrice.Value.ToString(CultureInfo.InvariantCulture));

        var url = "api/Clothes" + (query.Count > 0 ? "?" + string.Join("&", query) : string.Empty);
        return await SendAsync<List<ClotheListDto>>(
            HttpMethod.Get, url, requiresAuth: false, cancellationToken: cancellationToken);
    }

    public async Task<ClotheDetailsDto> GetClotheDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await SendAsync<ClotheDetailsDto>(
            HttpMethod.Get, $"api/Clothes/{id}", requiresAuth: false, cancellationToken: cancellationToken);
    }

    public async Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(
            HttpMethod.Post, "api/Auth/register", request, requiresAuth: false, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task LoginAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync<LoginResponse>(
            HttpMethod.Post,
            "api/Auth/login",
            new LoginRequest { Login = login, Password = password },
            requiresAuth: false,
            cancellationToken: cancellationToken);

        if (string.IsNullOrWhiteSpace(response.AccessToken))
            throw new ApiException(HttpStatusCode.Unauthorized, "API не вернул JWT-токен.");

        AccessToken = response.AccessToken;

        try
        {
            CurrentUser = await SendAsync<CurrentUserDto>(
                HttpMethod.Get, "api/Auth/me", requiresAuth: true, cancellationToken: cancellationToken);
        }
        catch
        {
            Logout();
            throw;
        }
    }

    public void Logout()
    {
        AccessToken = null;
        CurrentUser = null;
    }

    private async Task<T> SendAsync<T>(
        HttpMethod method,
        string url,
        object? body = null,
        bool requiresAuth = false,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(method, url, body, requiresAuth, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<T>(_jsonOptions, cancellationToken);
        return result ?? throw new ApiException(response.StatusCode, "API вернул пустой ответ.");
    }

    private async Task<HttpResponseMessage> SendRawAsync(
        HttpMethod method,
        string url,
        object? body,
        bool requiresAuth,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);

        if (body is not null)
            request.Content = JsonContent.Create(body, options: _jsonOptions);

        if (requiresAuth)
        {
            if (string.IsNullOrWhiteSpace(AccessToken))
                throw new ApiException(HttpStatusCode.Unauthorized, "Сначала войдите в аккаунт.");

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        }

        // HttpRequestMessage.Dispose() не уничтожает полученный response.
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = ExtractErrorMessage(raw);
        throw new ApiException(response.StatusCode, message);
    }

    private static string ExtractErrorMessage(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return "API вернул ошибку без описания.";

        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;

            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var propertyName in new[] { "message", "title", "detail" })
                {
                    if (root.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String)
                        return value.GetString() ?? raw;
                }
            }
        }
        catch (JsonException)
        {
            // Ответ не является JSON — покажем исходный текст.
        }

        return raw;
    }
}

public sealed class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public ApiException(HttpStatusCode statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}
