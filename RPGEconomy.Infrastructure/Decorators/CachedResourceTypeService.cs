using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Domain.Common;
using RPGEconomy.Infrastructure.Caching;

namespace RPGEconomy.Infrastructure.Decorators;

public class CachedResourceTypeService : IResourceTypeService
{
    private const string CatalogName = "resource-types";

    private readonly IResourceTypeService _inner;
    private readonly CatalogCache _cache;

    public CachedResourceTypeService(IResourceTypeService inner, CatalogCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<Result<ResourceTypeDto>> GetByIdAsync(int id) =>
        _cache.GetOrCreateAsync(CatalogName, $"id:{id}", () => _inner.GetByIdAsync(id));

    public Task<Result<IReadOnlyList<ResourceTypeDto>>> GetAllAsync() =>
        _cache.GetOrCreateAsync(CatalogName, "all", _inner.GetAllAsync);

    public Task<Result<IReadOnlyList<ResourceTypeDto>>> SearchByNameAsync(string search)
    {
        var normalizedSearch = search.Trim();
        return normalizedSearch.Length == 0
            ? GetAllAsync()
            : _cache.GetOrCreateAsync(
                CatalogName,
                $"search:{CatalogCache.HashSearch(normalizedSearch)}",
                () => _inner.SearchByNameAsync(normalizedSearch));
    }

    public async Task<Result<ResourceTypeDto>> CreateAsync(
        string name,
        string description,
        bool isRenewable,
        double regenerationRatePerDay)
    {
        var result = await _inner.CreateAsync(name, description, isRenewable, regenerationRatePerDay);
        if (result.IsSuccess)
            await _cache.InvalidateAsync(CatalogName);

        return result;
    }

    public async Task<Result<ResourceTypeDto>> UpdateAsync(
        int id,
        string name,
        string description,
        bool isRenewable,
        double regenerationRatePerDay)
    {
        var result = await _inner.UpdateAsync(id, name, description, isRenewable, regenerationRatePerDay);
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
