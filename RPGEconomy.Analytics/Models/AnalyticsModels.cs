namespace RPGEconomy.Analytics.Models;

public record SettlementAnalyticsSnapshot(
    int WorldId,
    int SettlementId,
    int CurrentDay,
    IReadOnlyList<ProductSnapshot> Products,
    IReadOnlyList<WarehouseItemSnapshot> Warehouse,
    IReadOnlyList<MarketProductSnapshot> MarketProducts,
    IReadOnlyList<BuildingSnapshot> Buildings,
    IReadOnlyList<RecipeSnapshot> Recipes,
    IReadOnlyList<PopulationGroupSnapshot> PopulationGroups);

public record ProductSnapshot(
    int ProductTypeId,
    string Name,
    decimal BasePrice);

public record WarehouseItemSnapshot(
    int ProductTypeId,
    decimal Quantity,
    string Quality);

public record MarketProductSnapshot(
    int ProductTypeId,
    decimal CurrentPrice,
    decimal Supply,
    decimal Demand);

public record BuildingSnapshot(
    int Id,
    string Name,
    int RecipeId,
    int WorkerCount,
    bool IsActive,
    IReadOnlyList<BuildingInputReserveSnapshot> InputReserves);

public record BuildingInputReserveSnapshot(
    int ProductTypeId,
    decimal Quantity);

public record RecipeSnapshot(
    int Id,
    string Name,
    double LaborDaysRequired,
    IReadOnlyList<RecipeIngredientSnapshot> Inputs,
    IReadOnlyList<RecipeIngredientSnapshot> Outputs);

public record RecipeIngredientSnapshot(
    int ProductTypeId,
    decimal Quantity);

public record PopulationGroupSnapshot(
    int Id,
    string Name,
    int PopulationSize,
    decimal ReserveCoverageTicks,
    IReadOnlyList<ConsumptionProfileItemSnapshot> ConsumptionProfile,
    IReadOnlyList<PopulationStockItemSnapshot> StockItems);

public record ConsumptionProfileItemSnapshot(
    int ProductTypeId,
    decimal AmountPerPersonPerTick);

public record PopulationStockItemSnapshot(
    int ProductTypeId,
    decimal Quantity);

public record SettlementAnalyticsReport(
    int SettlementId,
    IReadOnlyList<EconomyRecommendation> Recommendations);

public record EconomyRecommendation(
    string Severity,
    string Category,
    string Message,
    IReadOnlyList<int> RelatedProductTypeIds,
    int? BuildingId = null);
