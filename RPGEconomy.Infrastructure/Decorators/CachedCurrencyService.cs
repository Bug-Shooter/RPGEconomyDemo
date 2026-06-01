using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Domain.Common;
using RPGEconomy.Infrastructure.Caching;

namespace RPGEconomy.Infrastructure.Decorators;

public class CachedCurrencyService : ICurrencyService
{
    private const string CatalogName = "currencies";

    private readonly ICurrencyService _inner;
    private readonly CatalogCache _cache;

    public CachedCurrencyService(ICurrencyService inner, CatalogCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<Result<CurrencyDto>> GetByIdAsync(int id) =>
        _cache.GetOrCreateAsync(CatalogName, $"id:{id}", () => _inner.GetByIdAsync(id));

    public Task<Result<IReadOnlyList<CurrencyDto>>> GetAllAsync() =>
        _cache.GetOrCreateAsync(CatalogName, "all", _inner.GetAllAsync);

    public async Task<Result<CurrencyDto>> CreateAsync(
        string name,
        string code,
        decimal exchangeRateToBase)
    {
        var result = await _inner.CreateAsync(name, code, exchangeRateToBase);
        if (result.IsSuccess)
            await _cache.InvalidateAsync(CatalogName);

        return result;
    }

    public async Task<Result<CurrencyDto>> UpdateAsync(
        int id,
        string name,
        string code,
        decimal exchangeRateToBase)
    {
        var result = await _inner.UpdateAsync(id, name, code, exchangeRateToBase);
        if (result.IsSuccess)
            await _cache.InvalidateAsync(CatalogName);

        return result;
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var result = await _inner.DeleteAsync(id);
        if (result.IsSuccess)
            await _cache.InvalidateAsync(CatalogName);

        return result;
    }
}
