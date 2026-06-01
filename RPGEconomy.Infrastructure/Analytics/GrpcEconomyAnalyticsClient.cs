using System.Globalization;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using RPGEconomy.Analytics.Grpc;
using RPGEconomy.Application.Abstractions.Analytics;
using RPGEconomy.Application.DTOs.Analytics;
using RPGEconomy.Domain.Common;

namespace RPGEconomy.Infrastructure.Analytics;

public class GrpcEconomyAnalyticsClient : IEconomyAnalyticsClient
{
    private readonly EconomyAnalytics.EconomyAnalyticsClient _client;
    private readonly ILogger<GrpcEconomyAnalyticsClient> _logger;

    public GrpcEconomyAnalyticsClient(
        EconomyAnalytics.EconomyAnalyticsClient client,
        ILogger<GrpcEconomyAnalyticsClient> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<Result<SettlementAnalyticsReportDto>> AnalyzeSettlementAsync(
        SettlementAnalyticsSnapshotDto snapshot,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.AnalyzeSettlementAsync(
                MapRequest(snapshot),
                cancellationToken: cancellationToken);

            return Result<SettlementAnalyticsReportDto>.Success(MapResponse(response));
        }
        catch (RpcException exception) when (exception.StatusCode is not StatusCode.Cancelled)
        {
            _logger.LogWarning(exception, "Analytics gRPC call failed for settlement {SettlementId}", snapshot.SettlementId);
            return Result<SettlementAnalyticsReportDto>.Failure($"{AnalyticsErrorPrefixes.ServiceUnavailable}{exception.Status.Detail}");
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(exception, "Analytics gRPC client is not configured for settlement {SettlementId}", snapshot.SettlementId);
            return Result<SettlementAnalyticsReportDto>.Failure($"{AnalyticsErrorPrefixes.ServiceUnavailable}{exception.Message}");
        }
    }

    private static AnalyzeSettlementRequest MapRequest(SettlementAnalyticsSnapshotDto snapshot)
    {
        var request = new AnalyzeSettlementRequest
        {
            WorldId = snapshot.WorldId,
            SettlementId = snapshot.SettlementId,
            CurrentDay = snapshot.CurrentDay
        };

        request.Products.AddRange(snapshot.Products.Select(product => new Product
        {
            ProductTypeId = product.ProductTypeId,
            Name = product.Name,
            BasePrice = FormatDecimal(product.BasePrice)
        }));
        request.Warehouse.AddRange(snapshot.Warehouse.Select(item => new WarehouseItem
        {
            ProductTypeId = item.ProductTypeId,
            Quantity = FormatDecimal(item.Quantity),
            Quality = item.Quality
        }));
        request.MarketProducts.AddRange(snapshot.MarketProducts.Select(product => new MarketProduct
        {
            ProductTypeId = product.ProductTypeId,
            CurrentPrice = FormatDecimal(product.CurrentPrice),
            Supply = FormatDecimal(product.Supply),
            Demand = FormatDecimal(product.Demand)
        }));
        request.Buildings.AddRange(snapshot.Buildings.Select(building =>
        {
            var item = new Building
            {
                Id = building.Id,
                Name = building.Name,
                RecipeId = building.RecipeId,
                WorkerCount = building.WorkerCount,
                IsActive = building.IsActive
            };
            item.InputReserves.AddRange(building.InputReserves.Select(reserve => new BuildingInputReserve
            {
                ProductTypeId = reserve.ProductTypeId,
                Quantity = FormatDecimal(reserve.Quantity)
            }));

            return item;
        }));
        request.Recipes.AddRange(snapshot.Recipes.Select(recipe =>
        {
            var item = new Recipe
            {
                Id = recipe.Id,
                Name = recipe.Name,
                LaborDaysRequired = recipe.LaborDaysRequired
            };
            item.Inputs.AddRange(recipe.Inputs.Select(MapIngredient));
            item.Outputs.AddRange(recipe.Outputs.Select(MapIngredient));
            return item;
        }));
        request.PopulationGroups.AddRange(snapshot.PopulationGroups.Select(group =>
        {
            var item = new PopulationGroup
            {
                Id = group.Id,
                Name = group.Name,
                PopulationSize = group.PopulationSize,
                ReserveCoverageTicks = FormatDecimal(group.ReserveCoverageTicks)
            };
            item.ConsumptionProfile.AddRange(group.ConsumptionProfile.Select(profile => new ConsumptionProfileItem
            {
                ProductTypeId = profile.ProductTypeId,
                AmountPerPersonPerTick = FormatDecimal(profile.AmountPerPersonPerTick)
            }));
            item.StockItems.AddRange(group.StockItems.Select(stock => new PopulationStockItem
            {
                ProductTypeId = stock.ProductTypeId,
                Quantity = FormatDecimal(stock.Quantity)
            }));

            return item;
        }));

        return request;
    }

    private static RecipeIngredient MapIngredient(RecipeIngredientAnalyticsSnapshotDto ingredient) =>
        new()
        {
            ProductTypeId = ingredient.ProductTypeId,
            Quantity = FormatDecimal(ingredient.Quantity)
        };

    private static SettlementAnalyticsReportDto MapResponse(AnalyzeSettlementReport report) =>
        new(
            report.SettlementId,
            report.Recommendations.Select(recommendation => new EconomyRecommendationDto(
                recommendation.Severity,
                recommendation.Category,
                recommendation.Message,
                recommendation.RelatedProductTypeIds.ToList().AsReadOnly(),
                recommendation.HasBuildingId ? recommendation.BuildingId : null)).ToList().AsReadOnly());

    private static string FormatDecimal(decimal value) =>
        value.ToString(CultureInfo.InvariantCulture);
}
