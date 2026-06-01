using FluentAssertions;
using RPGEconomy.Analytics.Models;
using RPGEconomy.Analytics.Services;

namespace RPGEconomy.Analytics.Tests;

public class EconomyAnalyticsAdvisorTests
{
    [Fact]
    public void AnalyzeSettlement_Should_Detect_Shortage_When_Demand_Exceeds_Supply()
    {
        var snapshot = BalancedSnapshot() with
        {
            MarketProducts = [new MarketProductSnapshot(1, 10m, 3m, 5m)]
        };

        var report = new EconomyAnalyticsAdvisor().AnalyzeSettlement(snapshot);

        report.Recommendations.Should().ContainSingle(x => x.Category == "Shortage" && x.Severity == "Medium");
    }

    [Fact]
    public void AnalyzeSettlement_Should_Detect_Oversupply_When_Supply_Is_Much_Higher_Than_Demand()
    {
        var snapshot = BalancedSnapshot() with
        {
            MarketProducts = [new MarketProductSnapshot(1, 10m, 10m, 4m)]
        };

        var report = new EconomyAnalyticsAdvisor().AnalyzeSettlement(snapshot);

        report.Recommendations.Should().ContainSingle(x => x.Category == "Oversupply" && x.Severity == "Low");
    }

    [Fact]
    public void AnalyzeSettlement_Should_Detect_Reserve_Risk()
    {
        var snapshot = BalancedSnapshot() with
        {
            PopulationGroups =
            [
                new PopulationGroupSnapshot(
                    1,
                    "Peasants",
                    10,
                    2m,
                    [new ConsumptionProfileItemSnapshot(1, 1m)],
                    [new PopulationStockItemSnapshot(1, 5m)])
            ]
        };

        var report = new EconomyAnalyticsAdvisor().AnalyzeSettlement(snapshot);

        report.Recommendations.Should().ContainSingle(x => x.Category == "ReserveRisk" && x.Severity == "High");
    }

    [Fact]
    public void AnalyzeSettlement_Should_Detect_Production_Bottleneck()
    {
        var snapshot = BalancedSnapshot() with
        {
            Recipes =
            [
                new RecipeSnapshot(
                    1,
                    "Bakery",
                    1,
                    [new RecipeIngredientSnapshot(1, 4m)],
                    [new RecipeIngredientSnapshot(2, 1m)])
            ],
            Buildings =
            [
                new BuildingSnapshot(
                    10,
                    "Bakery",
                    1,
                    1,
                    true,
                    [new BuildingInputReserveSnapshot(1, 2m)])
            ]
        };

        var report = new EconomyAnalyticsAdvisor().AnalyzeSettlement(snapshot);

        report.Recommendations.Should().ContainSingle(x =>
            x.Category == "ProductionBottleneck" &&
            x.Severity == "High" &&
            x.BuildingId == 10);
    }

    [Fact]
    public void AnalyzeSettlement_Should_Return_Empty_Report_For_Balanced_Input()
    {
        var report = new EconomyAnalyticsAdvisor().AnalyzeSettlement(BalancedSnapshot());

        report.Recommendations.Should().BeEmpty();
    }

    private static SettlementAnalyticsSnapshot BalancedSnapshot() =>
        new(
            1,
            1,
            0,
            [new ProductSnapshot(1, "Grain", 10m), new ProductSnapshot(2, "Bread", 12m)],
            [new WarehouseItemSnapshot(1, 10m, "Normal")],
            [new MarketProductSnapshot(1, 10m, 5m, 5m)],
            [],
            [],
            []);
}
