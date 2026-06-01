using System.Globalization;
using Grpc.Core;
using RPGEconomy.Analytics.Grpc;
using RPGEconomy.Analytics.Models;
using RPGEconomy.Analytics.Services;

namespace RPGEconomy.Analytics.Service.Services;

public class EconomyAnalyticsGrpcService : EconomyAnalytics.EconomyAnalyticsBase
{
    private readonly EconomyAnalyticsAdvisor _advisor;

    public EconomyAnalyticsGrpcService(EconomyAnalyticsAdvisor advisor)
        => _advisor = advisor;

    public override Task<AnalyzeSettlementReport> AnalyzeSettlement(
        AnalyzeSettlementRequest request,
        ServerCallContext context)
    {
        var report = _advisor.AnalyzeSettlement(MapSnapshot(request));
        return Task.FromResult(MapReport(report));
    }

    private static SettlementAnalyticsSnapshot MapSnapshot(AnalyzeSettlementRequest request) =>
        new(
            request.WorldId,
            request.SettlementId,
            request.CurrentDay,
            request.Products.Select(product => new ProductSnapshot(
                product.ProductTypeId,
                product.Name,
                ParseDecimal(product.BasePrice))).ToList().AsReadOnly(),
            request.Warehouse.Select(item => new WarehouseItemSnapshot(
                item.ProductTypeId,
                ParseDecimal(item.Quantity),
                item.Quality)).ToList().AsReadOnly(),
            request.MarketProducts.Select(product => new MarketProductSnapshot(
                product.ProductTypeId,
                ParseDecimal(product.CurrentPrice),
                ParseDecimal(product.Supply),
                ParseDecimal(product.Demand))).ToList().AsReadOnly(),
            request.Buildings.Select(building => new BuildingSnapshot(
                building.Id,
                building.Name,
                building.RecipeId,
                building.WorkerCount,
                building.IsActive,
                building.InputReserves.Select(reserve => new BuildingInputReserveSnapshot(
                    reserve.ProductTypeId,
                    ParseDecimal(reserve.Quantity))).ToList().AsReadOnly())).ToList().AsReadOnly(),
            request.Recipes.Select(recipe => new RecipeSnapshot(
                recipe.Id,
                recipe.Name,
                recipe.LaborDaysRequired,
                recipe.Inputs.Select(MapIngredient).ToList().AsReadOnly(),
                recipe.Outputs.Select(MapIngredient).ToList().AsReadOnly())).ToList().AsReadOnly(),
            request.PopulationGroups.Select(group => new PopulationGroupSnapshot(
                group.Id,
                group.Name,
                group.PopulationSize,
                ParseDecimal(group.ReserveCoverageTicks),
                group.ConsumptionProfile.Select(item => new ConsumptionProfileItemSnapshot(
                    item.ProductTypeId,
                    ParseDecimal(item.AmountPerPersonPerTick))).ToList().AsReadOnly(),
                group.StockItems.Select(item => new PopulationStockItemSnapshot(
                    item.ProductTypeId,
                    ParseDecimal(item.Quantity))).ToList().AsReadOnly())).ToList().AsReadOnly());

    private static RecipeIngredientSnapshot MapIngredient(RecipeIngredient ingredient) =>
        new(ingredient.ProductTypeId, ParseDecimal(ingredient.Quantity));

    private static AnalyzeSettlementReport MapReport(SettlementAnalyticsReport report)
    {
        var response = new AnalyzeSettlementReport { SettlementId = report.SettlementId };
        response.Recommendations.AddRange(report.Recommendations.Select(recommendation =>
        {
            var item = new Recommendation
            {
                Severity = recommendation.Severity,
                Category = recommendation.Category,
                Message = recommendation.Message
            };
            item.RelatedProductTypeIds.AddRange(recommendation.RelatedProductTypeIds);
            if (recommendation.BuildingId.HasValue)
                item.BuildingId = recommendation.BuildingId.Value;

            return item;
        }));

        return response;
    }

    private static decimal ParseDecimal(string value) =>
        decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture);
}
