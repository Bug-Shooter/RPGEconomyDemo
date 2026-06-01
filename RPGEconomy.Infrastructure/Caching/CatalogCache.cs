using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using RPGEconomy.Domain.Common;

namespace RPGEconomy.Infrastructure.Caching;

public sealed class CatalogCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;
    private readonly RedisCacheSettings _settings;
    private readonly ILogger<CatalogCache> _logger;

    public CatalogCache(
        IDistributedCache cache,
        RedisCacheSettings settings,
        ILogger<CatalogCache> logger)
    {
        _cache = cache;
        _settings = settings;
        _logger = logger;
    }

    public async Task<Result<T>> GetOrCreateAsync<T>(
        string catalogName,
        string entryKey,
        Func<Task<Result<T>>> factory)
    {
        var cacheKey = await TryBuildVersionedKeyAsync(catalogName, entryKey);
        if (cacheKey is not null)
        {
            var cached = await TryGetAsync<T>(cacheKey);
            if (cached.Found)
                return Result<T>.Success(cached.Value!);
        }

        var result = await factory();
        if (result.IsSuccess && result.Value is not null && cacheKey is not null)
            await TrySetAsync(cacheKey, result.Value);

        return result;
    }

    public async Task InvalidateAsync(string catalogName)
    {
        try
        {
            await _cache.SetStringAsync(
                BuildVersionKey(catalogName),
                Guid.NewGuid().ToString("N"),
                new DistributedCacheEntryOptions());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis catalog cache invalidation failed. Catalog={Catalog}", catalogName);
        }
    }

    public static string HashSearch(string normalizedSearch) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedSearch))).ToLowerInvariant();

    private async Task<string?> TryBuildVersionedKeyAsync(string catalogName, string entryKey)
    {
        var version = await TryGetVersionAsync(catalogName);
        return version is null ? null : $"catalog:{catalogName}:{version}:{entryKey}";
    }

    private async Task<string?> TryGetVersionAsync(string catalogName)
    {
        var versionKey = BuildVersionKey(catalogName);

        try
        {
            var version = await _cache.GetStringAsync(versionKey);
            if (!string.IsNullOrWhiteSpace(version))
                return version;

            version = Guid.NewGuid().ToString("N");
            await _cache.SetStringAsync(versionKey, version, new DistributedCacheEntryOptions());
            return version;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis catalog cache version read failed. Catalog={Catalog}", catalogName);
            return null;
        }
    }

    private async Task<(bool Found, T? Value)> TryGetAsync<T>(string cacheKey)
    {
        try
        {
            var cached = await _cache.GetStringAsync(cacheKey);
            if (string.IsNullOrWhiteSpace(cached))
                return (false, default);

            var value = JsonSerializer.Deserialize<T>(cached, JsonOptions);
            return value is null ? (false, default) : (true, value);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis catalog cache read failed. Key={CacheKey}", cacheKey);
            return (false, default);
        }
    }

    private async Task TrySetAsync<T>(string cacheKey, T value)
    {
        try
        {
            var serialized = JsonSerializer.Serialize(value, JsonOptions);
            await _cache.SetStringAsync(
                cacheKey,
                serialized,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = _settings.CatalogTtl });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis catalog cache write failed. Key={CacheKey}", cacheKey);
        }
    }

    private static string BuildVersionKey(string catalogName) => $"catalog:{catalogName}:version";
}
