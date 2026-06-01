using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Domain.Common;
using RPGEconomy.Infrastructure.Caching;

namespace RPGEconomy.Infrastructure.Decorators;

public class CachedRecipeService : IRecipeService
{
    private const string CatalogName = "recipes";

    private readonly IRecipeService _inner;
    private readonly CatalogCache _cache;

    public CachedRecipeService(IRecipeService inner, CatalogCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<Result<RecipeDto>> GetByIdAsync(int id) =>
        _cache.GetOrCreateAsync(CatalogName, $"id:{id}", () => _inner.GetByIdAsync(id));

    public Task<Result<IReadOnlyList<RecipeDto>>> GetAllAsync() =>
        _cache.GetOrCreateAsync(CatalogName, "all", _inner.GetAllAsync);

    public Task<Result<IReadOnlyList<RecipeDto>>> SearchByNameAsync(string search)
    {
        var normalizedSearch = search.Trim();
        return normalizedSearch.Length == 0
            ? GetAllAsync()
            : _cache.GetOrCreateAsync(
                CatalogName,
                $"search:{CatalogCache.HashSearch(normalizedSearch)}",
                () => _inner.SearchByNameAsync(normalizedSearch));
    }

    public async Task<Result<RecipeDto>> CreateAsync(
        string name,
        double laborDaysRequired,
        IEnumerable<RecipeIngredientDto> inputs,
        IEnumerable<RecipeIngredientDto> outputs)
    {
        var result = await _inner.CreateAsync(name, laborDaysRequired, inputs, outputs);
        if (result.IsSuccess)
            await _cache.InvalidateAsync(CatalogName);

        return result;
    }

    public async Task<Result<RecipeDto>> UpdateAsync(
        int id,
        string name,
        double laborDaysRequired,
        IEnumerable<RecipeIngredientDto> inputs,
        IEnumerable<RecipeIngredientDto> outputs)
    {
        var result = await _inner.UpdateAsync(id, name, laborDaysRequired, inputs, outputs);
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
