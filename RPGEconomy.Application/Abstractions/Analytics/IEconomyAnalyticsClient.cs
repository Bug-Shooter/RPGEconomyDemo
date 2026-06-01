using RPGEconomy.Application.DTOs.Analytics;
using RPGEconomy.Domain.Common;

namespace RPGEconomy.Application.Abstractions.Analytics;

public interface IEconomyAnalyticsClient
{
    Task<Result<SettlementAnalyticsReportDto>> AnalyzeSettlementAsync(
        SettlementAnalyticsSnapshotDto snapshot,
        CancellationToken cancellationToken = default);
}
