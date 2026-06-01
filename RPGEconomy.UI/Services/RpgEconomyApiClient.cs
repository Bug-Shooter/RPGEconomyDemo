using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using RPGEconomy.UI.Models;

namespace RPGEconomy.UI.Services;

public sealed class RpgEconomyApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly AuthState _authState;

    public RpgEconomyApiClient(HttpClient httpClient, AuthState authState)
    {
        _httpClient = httpClient;
        _authState = authState;
    }

    public Task<AuthTokenResponse> LoginAsync(LoginRequest request) =>
        SendAsync<AuthTokenResponse>(HttpMethod.Post, "api/auth/login", request, authorize: false);

    public Task<IReadOnlyList<WorldDto>> GetWorldsAsync() => GetAsync<IReadOnlyList<WorldDto>>("api/worlds");
    public Task<WorldDto> CreateWorldAsync(CreateWorldRequest request) => SendAsync<WorldDto>(HttpMethod.Post, "api/worlds", request);
    public Task<WorldDto> UpdateWorldAsync(int id, CreateWorldRequest request) => SendAsync<WorldDto>(HttpMethod.Put, $"api/worlds/{id}", request);
    public Task DeleteWorldAsync(int id) => SendAsync(HttpMethod.Delete, $"api/worlds/{id}");

    public Task<IReadOnlyList<SettlementListItemDto>> GetSettlementsAsync(int worldId) =>
        GetAsync<IReadOnlyList<SettlementListItemDto>>($"api/worlds/{worldId}/settlements");

    public Task<SettlementDetailsDto> GetSettlementAsync(int worldId, int settlementId) =>
        GetAsync<SettlementDetailsDto>($"api/worlds/{worldId}/settlements/{settlementId}");

    public Task<SettlementDetailsDto> CreateSettlementAsync(int worldId, SettlementRequest request) =>
        SendAsync<SettlementDetailsDto>(HttpMethod.Post, $"api/worlds/{worldId}/settlements", request);

    public Task<SettlementDetailsDto> UpdateSettlementAsync(int worldId, int settlementId, SettlementRequest request) =>
        SendAsync<SettlementDetailsDto>(HttpMethod.Put, $"api/worlds/{worldId}/settlements/{settlementId}", request);

    public Task DeleteSettlementAsync(int worldId, int settlementId) =>
        SendAsync(HttpMethod.Delete, $"api/worlds/{worldId}/settlements/{settlementId}");

    public Task<IReadOnlyList<ProductTypeDto>> GetProductsAsync(string? search = null) =>
        GetAsync<IReadOnlyList<ProductTypeDto>>(AddSearch("api/products", search));

    public Task<ProductTypeDto> CreateProductAsync(CreateProductTypeRequest request) =>
        SendAsync<ProductTypeDto>(HttpMethod.Post, "api/products", request);

    public Task<ProductTypeDto> UpdateProductAsync(int id, CreateProductTypeRequest request) =>
        SendAsync<ProductTypeDto>(HttpMethod.Put, $"api/products/{id}", request);

    public Task DeleteProductAsync(int id) => SendAsync(HttpMethod.Delete, $"api/products/{id}");

    public Task<IReadOnlyList<ResourceTypeDto>> GetResourcesAsync(string? search = null) =>
        GetAsync<IReadOnlyList<ResourceTypeDto>>(AddSearch("api/resources", search));

    public Task<ResourceTypeDto> CreateResourceAsync(CreateResourceTypeRequest request) =>
        SendAsync<ResourceTypeDto>(HttpMethod.Post, "api/resources", request);

    public Task DeleteResourceAsync(int id) => SendAsync(HttpMethod.Delete, $"api/resources/{id}");

    public Task<IReadOnlyList<CurrencyDto>> GetCurrenciesAsync() => GetAsync<IReadOnlyList<CurrencyDto>>("api/currencies");

    public Task<CurrencyDto> CreateCurrencyAsync(CreateCurrencyRequest request) =>
        SendAsync<CurrencyDto>(HttpMethod.Post, "api/currencies", request);

    public Task DeleteCurrencyAsync(int id) => SendAsync(HttpMethod.Delete, $"api/currencies/{id}");

    public Task<IReadOnlyList<RecipeDto>> GetRecipesAsync(string? search = null) =>
        GetAsync<IReadOnlyList<RecipeDto>>(AddSearch("api/recipes", search));

    public Task<RecipeDto> CreateRecipeAsync(CreateRecipeRequest request) =>
        SendAsync<RecipeDto>(HttpMethod.Post, "api/recipes", request);

    public Task DeleteRecipeAsync(int id) => SendAsync(HttpMethod.Delete, $"api/recipes/{id}");

    public Task<IReadOnlyList<MarketPriceDto>> GetMarketPricesAsync(int settlementId) =>
        GetAsync<IReadOnlyList<MarketPriceDto>>($"api/settlements/{settlementId}/market/prices");

    public Task RegisterMarketProductAsync(int settlementId, RegisterProductRequest request) =>
        SendAsync(HttpMethod.Post, $"api/settlements/{settlementId}/market/products", request);

    public Task UpdateMarketProductAsync(int settlementId, int productTypeId, UpdateMarketProductRequest request) =>
        SendAsync(HttpMethod.Put, $"api/settlements/{settlementId}/market/products/{productTypeId}", request);

    public Task<IReadOnlyList<InventoryItemDto>> GetWarehouseAsync(int settlementId) =>
        GetAsync<IReadOnlyList<InventoryItemDto>>($"api/settlements/{settlementId}/warehouse");

    public Task<IReadOnlyList<InventoryItemDto>> SetWarehouseStockAsync(int settlementId, SetWarehouseStockRequest request) =>
        SendAsync<IReadOnlyList<InventoryItemDto>>(HttpMethod.Put, $"api/settlements/{settlementId}/warehouse/items", request);

    public Task<IReadOnlyList<BuildingDto>> GetBuildingsAsync(int settlementId) =>
        GetAsync<IReadOnlyList<BuildingDto>>($"api/settlements/{settlementId}/buildings");

    public Task<BuildingDto> CreateBuildingAsync(int settlementId, CreateBuildingRequest request) =>
        SendAsync<BuildingDto>(HttpMethod.Post, $"api/settlements/{settlementId}/buildings", request);

    public Task ActivateBuildingAsync(int settlementId, int buildingId) =>
        SendAsync(HttpMethod.Patch, $"api/settlements/{settlementId}/buildings/{buildingId}/activate");

    public Task DeactivateBuildingAsync(int settlementId, int buildingId) =>
        SendAsync(HttpMethod.Patch, $"api/settlements/{settlementId}/buildings/{buildingId}/deactivate");

    public Task DeleteBuildingAsync(int settlementId, int buildingId) =>
        SendAsync(HttpMethod.Delete, $"api/settlements/{settlementId}/buildings/{buildingId}");

    public Task<IReadOnlyList<PopulationGroupDto>> GetPopulationGroupsAsync(int settlementId) =>
        GetAsync<IReadOnlyList<PopulationGroupDto>>($"api/settlements/{settlementId}/population-groups");

    public Task<PopulationGroupDto> CreatePopulationGroupAsync(int settlementId, CreatePopulationGroupRequest request) =>
        SendAsync<PopulationGroupDto>(HttpMethod.Post, $"api/settlements/{settlementId}/population-groups", request);

    public Task DeletePopulationGroupAsync(int settlementId, int groupId) =>
        SendAsync(HttpMethod.Delete, $"api/settlements/{settlementId}/population-groups/{groupId}");

    public Task<IReadOnlyList<EconomicEventDto>> GetEconomicEventsAsync(int settlementId) =>
        GetAsync<IReadOnlyList<EconomicEventDto>>($"api/settlements/{settlementId}/economic-events");

    public Task<EconomicEventDto> CreateEconomicEventAsync(int settlementId, CreateEconomicEventRequest request) =>
        SendAsync<EconomicEventDto>(HttpMethod.Post, $"api/settlements/{settlementId}/economic-events", request);

    public Task ActivateEconomicEventAsync(int settlementId, int eventId) =>
        SendAsync(HttpMethod.Post, $"api/settlements/{settlementId}/economic-events/{eventId}/activate");

    public Task DeactivateEconomicEventAsync(int settlementId, int eventId) =>
        SendAsync(HttpMethod.Post, $"api/settlements/{settlementId}/economic-events/{eventId}/deactivate");

    public Task<SettlementAnalyticsReportDto> GetAnalyticsAsync(int settlementId) =>
        GetAsync<SettlementAnalyticsReportDto>($"api/settlements/{settlementId}/analytics");

    public async Task<SimulationJobDto> AdvanceSimulationAsync(int worldId, int days)
    {
        using var request = CreateRequest(HttpMethod.Post, $"api/worlds/{worldId}/simulation/advance", new AdvanceTimeRequest(days));
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        return await SendAsync<SimulationJobDto>(request);
    }

    public Task<SimulationJobDto> GetSimulationJobAsync(int worldId, int jobId) =>
        GetAsync<SimulationJobDto>($"api/worlds/{worldId}/simulation/jobs/{jobId}");

    public Task<IReadOnlyList<SimulationJobDto>> GetSimulationJobsAsync(int worldId) =>
        GetAsync<IReadOnlyList<SimulationJobDto>>($"api/worlds/{worldId}/simulation/jobs");

    public Task<SimulationJobDto> CancelSimulationJobAsync(int worldId, int jobId, bool force = false) =>
        SendAsync<SimulationJobDto>(
            HttpMethod.Post,
            $"api/worlds/{worldId}/simulation/jobs/{jobId}/cancel{(force ? "?force=true" : string.Empty)}");

    private Task<T> GetAsync<T>(string uri) => SendAsync<T>(HttpMethod.Get, uri);

    private async Task<T> SendAsync<T>(HttpMethod method, string uri, object? body = null, bool authorize = true)
    {
        using var request = CreateRequest(method, uri, body, authorize);
        return await SendAsync<T>(request);
    }

    private async Task SendAsync(HttpMethod method, string uri, object? body = null)
    {
        using var request = CreateRequest(method, uri, body);
        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);
    }

    private async Task<T> SendAsync<T>(HttpRequestMessage request)
    {
        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);

        var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return value ?? throw new RpgEconomyApiException("API returned an empty response.", response.StatusCode);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string uri, object? body = null, bool authorize = true)
    {
        var request = new HttpRequestMessage(method, uri);

        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        if (authorize && !string.IsNullOrWhiteSpace(_authState.AccessToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _authState.AccessToken);

        return request;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        var error = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(error))
            error = response.ReasonPhrase ?? "Request failed.";

        throw new RpgEconomyApiException(CleanError(error), response.StatusCode);
    }

    private static string AddSearch(string uri, string? search) =>
        string.IsNullOrWhiteSpace(search) ? uri : $"{uri}?search={Uri.EscapeDataString(search)}";

    private static string CleanError(string error)
    {
        error = error.Trim();

        if (error.StartsWith('"') && error.EndsWith('"'))
        {
            try
            {
                return JsonSerializer.Deserialize<string>(error, JsonOptions) ?? error;
            }
            catch (JsonException)
            {
                return error;
            }
        }

        return error;
    }
}

public sealed class RpgEconomyApiException : Exception
{
    public RpgEconomyApiException(string message, HttpStatusCode statusCode) : base(message)
        => StatusCode = statusCode;

    public HttpStatusCode StatusCode { get; }
}
