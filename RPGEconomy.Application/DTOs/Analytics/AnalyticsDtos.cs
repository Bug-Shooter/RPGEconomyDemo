namespace RPGEconomy.Application.DTOs.Analytics;

public record SettlementAnalyticsSnapshotDto(
    int WorldId,
    int SettlementId,
    int CurrentDay,
    IReadOnlyList<ProductAnalyticsSnapshotDto> Products,
    IReadOnlyList<WarehouseItemAnalyticsSnapshotDto> Warehouse,
    IReadOnlyList<MarketProductAnalyticsSnapshotDto> MarketProducts,
    IReadOnlyList<BuildingAnalyticsSnapshotDto> Buildings,
    IReadOnlyList<RecipeAnalyticsSnapshotDto> Recipes,
    IReadOnlyList<PopulationGroupAnalyticsSnapshotDto> PopulationGroups);

public record ProductAnalyticsSnapshotDto(
    int ProductTypeId,
    string Name,
    decimal BasePrice);

public record WarehouseItemAnalyticsSnapshotDto(
    int ProductTypeId,
    decimal Quantity,
    string Quality);

public record MarketProductAnalyticsSnapshotDto(
    int ProductTypeId,
    decimal CurrentPrice,
    decimal Supply,
    decimal Demand);

public record BuildingAnalyticsSnapshotDto(
    int Id,
    string Name,
    int RecipeId,
    int WorkerCount,
    bool IsActive,
    IReadOnlyList<BuildingInputReserveAnalyticsSnapshotDto> InputReserves);

public record BuildingInputReserveAnalyticsSnapshotDto(
    int ProductTypeId,
    decimal Quantity);

public record RecipeAnalyticsSnapshotDto(
    int Id,
    string Name,
    double LaborDaysRequired,
    IReadOnlyList<RecipeIngredientAnalyticsSnapshotDto> Inputs,
    IReadOnlyList<RecipeIngredientAnalyticsSnapshotDto> Outputs);

public record RecipeIngredientAnalyticsSnapshotDto(
    int ProductTypeId,
    decimal Quantity);

public record PopulationGroupAnalyticsSnapshotDto(
    int Id,
    string Name,
    int PopulationSize,
    decimal ReserveCoverageTicks,
    IReadOnlyList<ConsumptionProfileItemAnalyticsSnapshotDto> ConsumptionProfile,
    IReadOnlyList<PopulationStockItemAnalyticsSnapshotDto> StockItems);

public record ConsumptionProfileItemAnalyticsSnapshotDto(
    int ProductTypeId,
    decimal AmountPerPersonPerTick);

public record PopulationStockItemAnalyticsSnapshotDto(
    int ProductTypeId,
    decimal Quantity);

public record SettlementAnalyticsReportDto(
    int SettlementId,
    IReadOnlyList<EconomyRecommendationDto> Recommendations);

public record EconomyRecommendationDto(
    string Severity,
    string Category,
    string Message,
    IReadOnlyList<int> RelatedProductTypeIds,
    int? BuildingId);
