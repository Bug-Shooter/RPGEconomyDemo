using RPGEconomy.Analytics.Models;

namespace RPGEconomy.Analytics.Services;

public class EconomyAnalyticsAdvisor
{
    public SettlementAnalyticsReport AnalyzeSettlement(SettlementAnalyticsSnapshot snapshot)
    {
        var recommendations = new List<EconomyRecommendation>();
        var products = snapshot.Products.ToDictionary(product => product.ProductTypeId);

        AddMarketRecommendations(snapshot, products, recommendations);
        AddReserveRecommendations(snapshot, recommendations);
        AddProductionRecommendations(snapshot, recommendations);

        return new SettlementAnalyticsReport(snapshot.SettlementId, recommendations.AsReadOnly());
    }

    private static void AddMarketRecommendations(
        SettlementAnalyticsSnapshot snapshot,
        IReadOnlyDictionary<int, ProductSnapshot> products,
        List<EconomyRecommendation> recommendations)
    {
        foreach (var product in snapshot.MarketProducts)
        {
            var name = GetProductName(products, product.ProductTypeId);

            if (product.Demand > product.Supply)
            {
                recommendations.Add(new EconomyRecommendation(
                    "Medium",
                    "Shortage",
                    $"{name}: demand {product.Demand} exceeds supply {product.Supply}.",
                    [product.ProductTypeId]));
            }

            if (product.Supply > 0m && (product.Demand == 0m || product.Supply >= product.Demand * 2m))
            {
                recommendations.Add(new EconomyRecommendation(
                    "Low",
                    "Oversupply",
                    $"{name}: supply {product.Supply} is much higher than demand {product.Demand}.",
                    [product.ProductTypeId]));
            }

            if (product.Demand > product.Supply &&
                products.TryGetValue(product.ProductTypeId, out var productDetails) &&
                product.CurrentPrice > productDetails.BasePrice)
            {
                recommendations.Add(new EconomyRecommendation(
                    "Medium",
                    "PricePressure",
                    $"{name}: current price {product.CurrentPrice} is above base price {productDetails.BasePrice} while demand exceeds supply.",
                    [product.ProductTypeId]));
            }
        }
    }

    private static void AddReserveRecommendations(
        SettlementAnalyticsSnapshot snapshot,
        List<EconomyRecommendation> recommendations)
    {
        foreach (var group in snapshot.PopulationGroups)
        {
            foreach (var item in group.ConsumptionProfile.Where(item => item.AmountPerPersonPerTick > 0m))
            {
                var desired = item.AmountPerPersonPerTick * group.PopulationSize * group.ReserveCoverageTicks;
                if (desired <= 0m)
                    continue;

                var stock = group.StockItems
                    .Where(stockItem => stockItem.ProductTypeId == item.ProductTypeId)
                    .Sum(stockItem => stockItem.Quantity);

                if (stock < desired)
                {
                    recommendations.Add(new EconomyRecommendation(
                        "High",
                        "ReserveRisk",
                        $"{group.Name}: reserve stock for product {item.ProductTypeId} is {stock}, below desired {desired}.",
                        [item.ProductTypeId]));
                }
            }
        }
    }

    private static void AddProductionRecommendations(
        SettlementAnalyticsSnapshot snapshot,
        List<EconomyRecommendation> recommendations)
    {
        var recipes = snapshot.Recipes.ToDictionary(recipe => recipe.Id);
        foreach (var building in snapshot.Buildings.Where(building => building.IsActive && building.WorkerCount > 0))
        {
            if (!recipes.TryGetValue(building.RecipeId, out var recipe))
                continue;

            var batchesPerTick = recipe.LaborDaysRequired <= 0
                ? 0
                : (int)Math.Floor(building.WorkerCount / recipe.LaborDaysRequired);

            if (batchesPerTick <= 0)
                continue;

            foreach (var input in recipe.Inputs.Where(input => input.Quantity > 0m))
            {
                var required = input.Quantity * batchesPerTick;
                var stock = building.InputReserves
                    .Where(reserve => reserve.ProductTypeId == input.ProductTypeId)
                    .Sum(reserve => reserve.Quantity);

                if (stock < required)
                {
                    recommendations.Add(new EconomyRecommendation(
                        "High",
                        "ProductionBottleneck",
                        $"{building.Name}: input reserve for product {input.ProductTypeId} is {stock}, below one tick requirement {required}.",
                        [input.ProductTypeId],
                        building.Id));
                }
            }
        }
    }

    private static string GetProductName(IReadOnlyDictionary<int, ProductSnapshot> products, int productTypeId) =>
        products.TryGetValue(productTypeId, out var product) ? product.Name : $"Product {productTypeId}";
}
