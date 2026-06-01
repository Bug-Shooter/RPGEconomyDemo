using FluentAssertions;
using RPGEconomy.Application.Abstractions.Analytics;
using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Application.DTOs.Analytics;
using RPGEconomy.Application.Services;
using RPGEconomy.Domain.Common;
using RPGEconomy.Domain.Markets;
using RPGEconomy.Domain.Population;
using RPGEconomy.Domain.Production;
using RPGEconomy.Domain.Resources;
using RPGEconomy.Domain.World;
using WorldEntity = RPGEconomy.Domain.World.World;

namespace RPGEconomy.Application.Tests;

public class SettlementAnalyticsServiceTests
{
    [Fact]
    public async Task AnalyzeSettlementAsync_Should_Return_NotFound_When_Settlement_Does_Not_Exist()
    {
        var client = new FakeAnalyticsClient();
        var service = CreateService(settlements: [], client: client);

        var result = await service.AnalyzeSettlementAsync(999, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().StartWith(SettlementAnalyticsService.NotFoundPrefix);
        client.LastSnapshot.Should().BeNull();
    }

    [Fact]
    public async Task AnalyzeSettlementAsync_Should_Build_Complete_Snapshot_And_Call_Client()
    {
        var settlement = new Settlement(2, 1, "Town");
        var warehouse = new Warehouse(3, settlement.Id);
        warehouse.AddItem(10, 12m, QualityGrade.Normal);
        var market = new Market(4, settlement.Id);
        market.RegisterProduct(10, 10m);
        market.UpdateProductState(10, 4m, 7m);
        var building = new Building(5, "Bakery", settlement.Id, 6, 2, true, 1m);
        building.ReceiveInputReserve(10, 3m);
        var recipe = ProductionRecipe.Create(
            "Bakery",
            1,
            [new RecipeIngredient(10, 2m)],
            [new RecipeIngredient(11, 1m)]).Value!;
        recipe = new ProductionRecipe(6, recipe.Name, recipe.LaborDaysRequired);
        recipe.Update("Bakery", 1, [new RecipeIngredient(10, 2m)], [new RecipeIngredient(11, 1m)]);
        var group = PopulationGroup.Create(
            settlement.Id,
            "Peasants",
            100,
            2m,
            [(10, 0.1m)]).Value!;
        group.ReceiveReserveStock(10, 5m);
        var client = new FakeAnalyticsClient();
        var service = CreateService(
            worlds: [new WorldEntity(1, "World", "Desc", 3)],
            settlements: [settlement],
            warehouses: [warehouse],
            markets: [market],
            buildings: [building],
            recipes: [recipe],
            populationGroups: [group],
            products: [new ProductType(10, "Grain", "Desc", 1m, 1d), new ProductType(11, "Bread", "Desc", 2m, 1d)],
            client: client);

        var result = await service.AnalyzeSettlementAsync(settlement.Id, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        client.LastSnapshot.Should().NotBeNull();
        client.LastSnapshot!.WorldId.Should().Be(1);
        client.LastSnapshot.CurrentDay.Should().Be(3);
        client.LastSnapshot.Warehouse.Should().ContainSingle(x => x.ProductTypeId == 10 && x.Quantity == 12m);
        client.LastSnapshot.MarketProducts.Should().ContainSingle(x => x.ProductTypeId == 10 && x.Demand == 7m);
        client.LastSnapshot.Buildings.Should().ContainSingle(x => x.Id == 5 && x.InputReserves.Count == 1);
        client.LastSnapshot.Recipes.Should().ContainSingle(x => x.Id == 6 && x.Inputs.Count == 1 && x.Outputs.Count == 1);
        client.LastSnapshot.PopulationGroups.Should().ContainSingle(x => x.Id == group.Id && x.StockItems.Count == 1);
        client.LastSnapshot.Products.Should().HaveCount(2);
    }

    [Fact]
    public async Task AnalyzeSettlementAsync_Should_Surface_Client_Failure()
    {
        var settlement = new Settlement(2, 1, "Town");
        var client = new FakeAnalyticsClient(
            Result<SettlementAnalyticsReportDto>.Failure($"{AnalyticsErrorPrefixes.ServiceUnavailable}offline"));
        var service = CreateService(
            worlds: [new WorldEntity(1, "World", "Desc", 0)],
            settlements: [settlement],
            warehouses: [new Warehouse(3, settlement.Id)],
            markets: [new Market(4, settlement.Id)],
            client: client);

        var result = await service.AnalyzeSettlementAsync(settlement.Id, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be($"{AnalyticsErrorPrefixes.ServiceUnavailable}offline");
    }

    private static SettlementAnalyticsService CreateService(
        IReadOnlyList<WorldEntity>? worlds = null,
        IReadOnlyList<Settlement>? settlements = null,
        IReadOnlyList<Warehouse>? warehouses = null,
        IReadOnlyList<Market>? markets = null,
        IReadOnlyList<Building>? buildings = null,
        IReadOnlyList<ProductionRecipe>? recipes = null,
        IReadOnlyList<PopulationGroup>? populationGroups = null,
        IReadOnlyList<ProductType>? products = null,
        FakeAnalyticsClient? client = null) =>
        new(
            new SettlementRepositoryFake(settlements ?? []),
            new WorldRepositoryFake(worlds ?? []),
            new WarehouseRepositoryFake(warehouses ?? []),
            new MarketRepositoryFake(markets ?? []),
            new BuildingRepositoryFake(buildings ?? []),
            new RecipeRepositoryFake(recipes ?? []),
            new PopulationGroupRepositoryFake(populationGroups ?? []),
            new ProductTypeRepositoryFake(products ?? []),
            client ?? new FakeAnalyticsClient());

    private sealed class FakeAnalyticsClient : IEconomyAnalyticsClient
    {
        private readonly Result<SettlementAnalyticsReportDto>? _result;

        public SettlementAnalyticsSnapshotDto? LastSnapshot { get; private set; }

        public FakeAnalyticsClient(Result<SettlementAnalyticsReportDto>? result = null)
            => _result = result;

        public Task<Result<SettlementAnalyticsReportDto>> AnalyzeSettlementAsync(
            SettlementAnalyticsSnapshotDto snapshot,
            CancellationToken cancellationToken = default)
        {
            LastSnapshot = snapshot;
            return Task.FromResult(_result ?? Result<SettlementAnalyticsReportDto>.Success(
                new SettlementAnalyticsReportDto(snapshot.SettlementId, [])));
        }
    }

    private sealed class WorldRepositoryFake : IWorldRepository
    {
        private readonly IReadOnlyDictionary<int, WorldEntity> _items;

        public WorldRepositoryFake(IReadOnlyList<WorldEntity> items) =>
            _items = items.ToDictionary(item => item.Id);

        public Task<WorldEntity?> GetByIdAsync(int id) => Task.FromResult(_items.GetValueOrDefault(id));
        public Task<IReadOnlyList<WorldEntity>> GetAllAsync() => Task.FromResult((IReadOnlyList<WorldEntity>)_items.Values.ToList());
        public Task<int> SaveAsync(WorldEntity entity) => Task.FromResult(entity.Id);
        public Task DeleteAsync(int id) => Task.CompletedTask;
    }

    private sealed class SettlementRepositoryFake : ISettlementRepository
    {
        private readonly IReadOnlyDictionary<int, Settlement> _items;

        public SettlementRepositoryFake(IReadOnlyList<Settlement> items) =>
            _items = items.ToDictionary(item => item.Id);

        public Task<Settlement?> GetByIdAsync(int id) => Task.FromResult(_items.GetValueOrDefault(id));
        public Task<IReadOnlyList<Settlement>> GetByWorldIdAsync(int worldId) =>
            Task.FromResult((IReadOnlyList<Settlement>)_items.Values.Where(item => item.WorldId == worldId).ToList());
        public Task<int> SaveAsync(Settlement entity) => Task.FromResult(entity.Id);
        public Task DeleteAsync(int id) => Task.CompletedTask;
    }

    private sealed class WarehouseRepositoryFake : IWarehouseRepository
    {
        private readonly IReadOnlyList<Warehouse> _items;

        public WarehouseRepositoryFake(IReadOnlyList<Warehouse> items) => _items = items;

        public Task<Warehouse?> GetByIdAsync(int id) => Task.FromResult(_items.FirstOrDefault(item => item.Id == id));
        public Task<Warehouse?> GetBySettlementIdAsync(int settlementId) =>
            Task.FromResult(_items.FirstOrDefault(item => item.SettlementId == settlementId));
        public Task<int> SaveAsync(Warehouse entity) => Task.FromResult(entity.Id);
        public Task DeleteAsync(int id) => Task.CompletedTask;
    }

    private sealed class MarketRepositoryFake : IMarketRepository
    {
        private readonly IReadOnlyList<Market> _items;

        public MarketRepositoryFake(IReadOnlyList<Market> items) => _items = items;

        public Task<Market?> GetByIdAsync(int id) => Task.FromResult(_items.FirstOrDefault(item => item.Id == id));
        public Task<Market?> GetBySettlementIdAsync(int settlementId) =>
            Task.FromResult(_items.FirstOrDefault(item => item.SettlementId == settlementId));
        public Task<int> SaveAsync(Market entity) => Task.FromResult(entity.Id);
        public Task DeleteAsync(int id) => Task.CompletedTask;
    }

    private sealed class BuildingRepositoryFake : IBuildingRepository
    {
        private readonly IReadOnlyList<Building> _items;

        public BuildingRepositoryFake(IReadOnlyList<Building> items) => _items = items;

        public Task<Building?> GetByIdAsync(int id) => Task.FromResult(_items.FirstOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<Building>> GetBySettlementIdAsync(int settlementId) =>
            Task.FromResult((IReadOnlyList<Building>)_items.Where(item => item.SettlementId == settlementId).ToList());
        public Task<int> SaveAsync(Building entity) => Task.FromResult(entity.Id);
        public Task DeleteAsync(int id) => Task.CompletedTask;
    }

    private sealed class RecipeRepositoryFake : IProductionRecipeRepository
    {
        private readonly IReadOnlyDictionary<int, ProductionRecipe> _items;

        public RecipeRepositoryFake(IReadOnlyList<ProductionRecipe> items) =>
            _items = items.ToDictionary(item => item.Id);

        public Task<ProductionRecipe?> GetByIdAsync(int id) => Task.FromResult(_items.GetValueOrDefault(id));
        public Task<IReadOnlyList<ProductionRecipe>> GetAllAsync() => Task.FromResult((IReadOnlyList<ProductionRecipe>)_items.Values.ToList());
        public Task<IReadOnlyList<ProductionRecipe>> SearchByNameAsync(string search) =>
            Task.FromResult((IReadOnlyList<ProductionRecipe>)_items.Values.Where(item => item.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList());
        public Task<int> SaveAsync(ProductionRecipe entity) => Task.FromResult(entity.Id);
        public Task DeleteAsync(int id) => Task.CompletedTask;
    }

    private sealed class PopulationGroupRepositoryFake : IPopulationGroupRepository
    {
        private readonly IReadOnlyList<PopulationGroup> _items;

        public PopulationGroupRepositoryFake(IReadOnlyList<PopulationGroup> items) => _items = items;

        public Task<PopulationGroup?> GetByIdAsync(int id) => Task.FromResult(_items.FirstOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<PopulationGroup>> GetBySettlementIdAsync(int settlementId) =>
            Task.FromResult((IReadOnlyList<PopulationGroup>)_items.Where(item => item.SettlementId == settlementId).ToList());
        public Task<int> SaveAsync(PopulationGroup entity) => Task.FromResult(entity.Id);
        public Task DeleteAsync(int id) => Task.CompletedTask;
    }

    private sealed class ProductTypeRepositoryFake : IProductTypeRepository
    {
        private readonly IReadOnlyDictionary<int, ProductType> _items;

        public ProductTypeRepositoryFake(IReadOnlyList<ProductType> items) =>
            _items = items.ToDictionary(item => item.Id);

        public Task<ProductType?> GetByIdAsync(int id) => Task.FromResult(_items.GetValueOrDefault(id));
        public Task<IReadOnlyList<ProductType>> GetAllAsync() => Task.FromResult((IReadOnlyList<ProductType>)_items.Values.ToList());
        public Task<IReadOnlyList<ProductType>> SearchByNameAsync(string search) =>
            Task.FromResult((IReadOnlyList<ProductType>)_items.Values.Where(item => item.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList());
        public Task<ProductType?> GetByNameAsync(string name) =>
            Task.FromResult(_items.Values.FirstOrDefault(item => item.Name == name));
        public Task<int> SaveAsync(ProductType entity) => Task.FromResult(entity.Id);
        public Task DeleteAsync(int id) => Task.CompletedTask;
        public Task<bool> IsInUseAsync(int id) => Task.FromResult(false);
    }
}
