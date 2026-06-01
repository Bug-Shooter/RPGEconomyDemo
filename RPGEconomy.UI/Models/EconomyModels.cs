namespace RPGEconomy.UI.Models;

public sealed record AuthTokenResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc);
public sealed record WorldDto(int Id, string Name, string Description, int CurrentDay);
public sealed record SettlementListItemDto(int SettlementId, string Name, int Population);
public sealed record SettlementDetailsDto(int SettlementId, string Name, int Population, IReadOnlyList<InventoryItemDto> Warehouse, IReadOnlyList<MarketPriceDto> Prices);
public sealed record ProductTypeDto(int Id, string Name, string Description, decimal BasePrice, double WeightPerUnit);
public sealed record ResourceTypeDto(int Id, string Name, string Description, bool IsRenewable, double RegenerationRatePerDay);
public sealed record CurrencyDto(int Id, string Name, string Code, decimal ExchangeRateToBase);
public sealed record RecipeDto(int Id, string Name, double LaborDaysRequired, IReadOnlyList<RecipeIngredientDto> Inputs, IReadOnlyList<RecipeIngredientDto> Outputs);
public sealed record RecipeIngredientDto(int ProductTypeId, decimal Quantity);
public sealed record InventoryItemDto(int ProductTypeId, string ProductName, decimal Quantity, string Quality);
public sealed record MarketPriceDto(int ProductTypeId, string ProductName, decimal Price, decimal Supply, decimal Demand);
public sealed record ReserveStockItemDto(int ProductTypeId, decimal Quantity);
public sealed record ConsumptionProfileItemDto(int ProductTypeId, decimal AmountPerPersonPerTick);
public sealed record EconomicEffectDto(int EffectType, decimal Value, int? PopulationGroupId, int? ProductTypeId);

public sealed record PopulationGroupDto(
    int Id,
    int SettlementId,
    string Name,
    int PopulationSize,
    decimal ReserveCoverageTicks,
    IReadOnlyList<ConsumptionProfileItemDto> ConsumptionProfile,
    IReadOnlyList<ReserveStockItemDto> StockItems);

public sealed record BuildingDto(
    int Id,
    string Name,
    int SettlementId,
    int RecipeId,
    int WorkerCount,
    bool IsActive,
    decimal InputReserveCoverageTicks,
    IReadOnlyList<ReserveStockItemDto> InputReserveStock);

public sealed record EconomicEventDto(
    int Id,
    int SettlementId,
    string Name,
    bool IsEnabled,
    int StartDay,
    int? EndDay,
    IReadOnlyList<EconomicEffectDto> Effects);

public sealed record SettlementAnalyticsReportDto(int SettlementId, IReadOnlyList<EconomyRecommendationDto> Recommendations);
public sealed record EconomyRecommendationDto(string Severity, string Category, string Message, IReadOnlyList<int> RelatedProductTypeIds, int? BuildingId);

public sealed record SimulationJobDto(
    int Id,
    int WorldId,
    int Days,
    int DaysCompleted,
    int Status,
    string IdempotencyKey,
    DateTime CreatedAtUtc,
    DateTime LastProgressAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    string? Error,
    SimulationResultDto? Result);

public sealed record SimulationResultDto(int WorldId, int DaysBefore, int DaysAfter, IReadOnlyList<SimulationSettlementDto> Settlements);
public sealed record SimulationSettlementDto(int SettlementId, string Name, int Population, IReadOnlyList<InventoryItemDto> Warehouse, IReadOnlyList<MarketPriceDto> Prices);
public sealed record ActiveSimulationJobConflict(int ActiveJobId);

public sealed record LoginRequest(string Email, string Password);
public sealed record CreateWorldRequest(string Name, string Description);
public sealed record SettlementRequest(string Name);
public sealed record CreateProductTypeRequest(string Name, string Description, decimal BasePrice, double WeightPerUnit);
public sealed record CreateResourceTypeRequest(string Name, string Description, bool IsRenewable, double RegenerationRatePerDay);
public sealed record CreateCurrencyRequest(string Name, string Code, decimal ExchangeRateToBase);
public sealed record CreateRecipeRequest(string Name, double LaborDaysRequired, IReadOnlyList<RecipeIngredientDto> Inputs, IReadOnlyList<RecipeIngredientDto> Outputs);
public sealed record RegisterProductRequest(int ProductTypeId, decimal InitialPrice);
public sealed record UpdateMarketProductRequest(decimal Supply, decimal Demand);
public sealed record SetWarehouseStockRequest(int ProductTypeId, decimal Quantity, string? Quality);
public sealed record CreateBuildingRequest(string Name, int RecipeId, int WorkerCount, decimal InputReserveCoverageTicks);
public sealed record UpdateBuildingRequest(string Name, int WorkerCount, decimal InputReserveCoverageTicks);
public sealed record CreatePopulationGroupRequest(string Name, int PopulationSize, decimal ReserveCoverageTicks, IReadOnlyList<ConsumptionProfileItemDto> ConsumptionProfile);
public sealed record CreateEconomicEventRequest(string Name, bool IsEnabled, int StartDay, int? EndDay, IReadOnlyList<EconomicEffectDto> Effects);
public sealed record AdvanceTimeRequest(int Days);
