using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Domain.Common;
using RPGEconomy.Infrastructure.Caching;

namespace RPGEconomy.Infrastructure.Decorators;

public class CachedProductTypeService : IProductTypeService
{
    private const string CatalogName = "product-types";

    private readonly IProductTypeService _inner;
    private readonly CatalogCache _cache;

    public CachedProductTypeService(IProductTypeService inner, CatalogCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<Result<ProductTypeDto>> GetByIdAsync(int id) =>
        _cache.GetOrCreateAsync(CatalogName, $"id:{id}", () => _inner.GetByIdAsync(id));

    public Task<Result<IReadOnlyList<ProductTypeDto>>> GetAllAsync() =>
        _cache.GetOrCreateAsync(CatalogName, "all", _inner.GetAllAsync);

    public Task<Result<IReadOnlyList<ProductTypeDto>>> SearchByNameAsync(string search)
    {
        var normalizedSearch = search.Trim();
        return normalizedSearch.Length == 0
            ? GetAllAsync()
            : _cache.GetOrCreateAsync(
                CatalogName,
                $"search:{CatalogCache.HashSearch(normalizedSearch)}",
                () => _inner.SearchByNameAsync(normalizedSearch));
    }

    public async Task<Result<ProductTypeDto>> CreateAsync(
        string name,
        string description,
        decimal basePrice,
        double weightPerUnit)
    {
        var result = await _inner.CreateAsync(name, description, basePrice, weightPerUnit);
        if (result.IsSuccess)
            await _cache.InvalidateAsync(CatalogName);

        return result;
    }

    public async Task<Result<ProductTypeDto>> UpdateAsync(
        int id,
        string name,
        string description,
        decimal basePrice,
        double weightPerUnit)
    {
        var result = await _inner.UpdateAsync(id, name, description, basePrice, weightPerUnit);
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
