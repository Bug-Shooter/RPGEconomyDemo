using RPGEconomy.Application.Abstractions.Analytics;
using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs.Analytics;
using RPGEconomy.Domain.Common;
using RPGEconomy.Domain.Population;
using RPGEconomy.Domain.Production;

namespace RPGEconomy.Application.Services;

public class SettlementAnalyticsService : ISettlementAnalyticsService
{
    public const string NotFoundPrefix = "NOT_FOUND:";

    private readonly ISettlementRepository _settlementRepository;
    private readonly IWorldRepository _worldRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IMarketRepository _marketRepository;
    private readonly IBuildingRepository _buildingRepository;
    private readonly IProductionRecipeRepository _recipeRepository;
    private readonly IPopulationGroupRepository _populationGroupRepository;
    private readonly IProductTypeRepository _productTypeRepository;
    private readonly IEconomyAnalyticsClient _analyticsClient;

    public SettlementAnalyticsService(
        ISettlementRepository settlementRepository,
        IWorldRepository worldRepository,
        IWarehouseRepository warehouseRepository,
        IMarketRepository marketRepository,
        IBuildingRepository buildingRepository,
        IProductionRecipeRepository recipeRepository,
        IPopulationGroupRepository populationGroupRepository,
        IProductTypeRepository productTypeRepository,
        IEconomyAnalyticsClient analyticsClient)
    {
        _settlementRepository = settlementRepository;
        _worldRepository = worldRepository;
        _warehouseRepository = warehouseRepository;
        _marketRepository = marketRepository;
        _buildingRepository = buildingRepository;
        _recipeRepository = recipeRepository;
        _populationGroupRepository = populationGroupRepository;
        _productTypeRepository = productTypeRepository;
        _analyticsClient = analyticsClient;
    }

    public async Task<Result<SettlementAnalyticsReportDto>> AnalyzeSettlementAsync(
        int settlementId,
        CancellationToken cancellationToken = default)
    {
        var settlement = await _settlementRepository.GetByIdAsync(settlementId);
        if (settlement is null)
            return Result<SettlementAnalyticsReportDto>.Failure($"{NotFoundPrefix}Settlement with id {settlementId} was not found");

        var world = await _worldRepository.GetByIdAsync(settlement.WorldId);
        if (world is null)
            return Result<SettlementAnalyticsReportDto>.Failure($"{NotFoundPrefix}World with id {settlement.WorldId} was not found");

        var warehouse = await _warehouseRepository.GetBySettlementIdAsync(settlementId);
        if (warehouse is null)
            return Result<SettlementAnalyticsReportDto>.Failure($"{NotFoundPrefix}Warehouse for settlement {settlementId} was not found");

        var market = await _marketRepository.GetBySettlementIdAsync(settlementId);
        if (market is null)
            return Result<SettlementAnalyticsReportDto>.Failure($"{NotFoundPrefix}Market for settlement {settlementId} was not found");

        var buildings = await _buildingRepository.GetBySettlementIdAsync(settlementId);
        var recipes = await _recipeRepository.GetAllAsync();
        var populationGroups = await _populationGroupRepository.GetBySettlementIdAsync(settlementId);
        var products = await _productTypeRepository.GetAllAsync();

        var snapshot = new SettlementAnalyticsSnapshotDto(
            world.Id,
            settlement.Id,
            world.CurrentDay,
            products.Select(product => new ProductAnalyticsSnapshotDto(
                product.Id,
                product.Name,
                product.BasePrice)).ToList().AsReadOnly(),
            warehouse.Items.Select(item => new WarehouseItemAnalyticsSnapshotDto(
                item.ProductTypeId,
                item.Quantity,
                item.Quality)).ToList().AsReadOnly(),
            market.Offers.Select(offer => new MarketProductAnalyticsSnapshotDto(
                offer.ProductTypeId,
                offer.CurrentPrice,
                offer.SupplyVolume,
                offer.DemandVolume)).ToList().AsReadOnly(),
            buildings.Select(MapBuilding).ToList().AsReadOnly(),
            recipes.Select(MapRecipe).ToList().AsReadOnly(),
            populationGroups.Select(MapPopulationGroup).ToList().AsReadOnly());

        return await _analyticsClient.AnalyzeSettlementAsync(snapshot, cancellationToken);
    }

    private static BuildingAnalyticsSnapshotDto MapBuilding(Building building) =>
        new(
            building.Id,
            building.Name,
            building.RecipeId,
            building.WorkerCount,
            building.IsActive,
            building.InputReserveItems.Select(item => new BuildingInputReserveAnalyticsSnapshotDto(
                item.ProductTypeId,
                item.Quantity)).ToList().AsReadOnly());

    private static RecipeAnalyticsSnapshotDto MapRecipe(ProductionRecipe recipe) =>
        new(
            recipe.Id,
            recipe.Name,
            recipe.LaborDaysRequired,
            recipe.Inputs.Select(MapIngredient).ToList().AsReadOnly(),
            recipe.Outputs.Select(MapIngredient).ToList().AsReadOnly());

    private static RecipeIngredientAnalyticsSnapshotDto MapIngredient(RecipeIngredient ingredient) =>
        new(ingredient.ProductTypeId, ingredient.Quantity);

    private static PopulationGroupAnalyticsSnapshotDto MapPopulationGroup(PopulationGroup group) =>
        new(
            group.Id,
            group.Name,
            group.PopulationSize,
            group.ReserveCoverageTicks,
            group.ConsumptionProfile.Select(item => new ConsumptionProfileItemAnalyticsSnapshotDto(
                item.ProductTypeId,
                item.AmountPerPersonPerTick)).ToList().AsReadOnly(),
            group.StockItems.Select(item => new PopulationStockItemAnalyticsSnapshotDto(
                item.ProductTypeId,
                item.Quantity)).ToList().AsReadOnly());
}
