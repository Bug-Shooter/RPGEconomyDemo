using RPGEconomy.Application.DTOs.Analytics;
using RPGEconomy.Domain.Common;

namespace RPGEconomy.Application.Abstractions.Services;

public interface ISettlementAnalyticsService
{
    Task<Result<SettlementAnalyticsReportDto>> AnalyzeSettlementAsync(
        int settlementId,
        CancellationToken cancellationToken = default);
}
