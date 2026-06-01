using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Domain.Common;
using RPGEconomy.Infrastructure.Caching;
using RPGEconomy.Infrastructure.Decorators;
using System.Text;

namespace RPGEconomy.Infrastructure.IntegrationTests;

public class CachedCatalogServiceTests
{
    private static readonly ProductTypeDto Bread = new(1, "Bread", "Desc", 10m, 1);
    private static readonly ProductTypeDto UpdatedBread = new(1, "Updated Bread", "Desc", 12m, 1);

    [Fact]
    public async Task GetByIdAsync_Should_Call_Inner_On_Miss_And_Return_Cached_Value_On_Hit()
    {
        var inner = new ProductTypeServiceFake
        {
            GetByIdResult = Result<ProductTypeDto>.Success(Bread)
        };
        var cache = new FakeDistributedCache();
        var service = CreateService(inner, cache);

        var first = await service.GetByIdAsync(1);
        var second = await service.GetByIdAsync(1);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        second.Value.Should().BeEquivalentTo(Bread);
        inner.GetByIdCalls.Should().Be(1);
        cache.Keys.Should().Contain(key => key.EndsWith(":id:1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetByIdAsync_Should_Not_Cache_Failure()
    {
        var inner = new ProductTypeServiceFake
        {
            GetByIdResult = Result<ProductTypeDto>.Failure("missing")
        };
        var cache = new FakeDistributedCache();
        var service = CreateService(inner, cache);

        await service.GetByIdAsync(404);
        await service.GetByIdAsync(404);

        inner.GetByIdCalls.Should().Be(2);
        cache.Keys.Should().NotContain(key => key.EndsWith(":id:404", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task Successful_Mutations_Should_Invalidate_Catalog_Version(string mutation)
    {
        var inner = new ProductTypeServiceFake
        {
            GetAllResult = Result<IReadOnlyList<ProductTypeDto>>.Success([Bread]),
            CreateResult = Result<ProductTypeDto>.Success(Bread),
            UpdateResult = Result<ProductTypeDto>.Success(UpdatedBread),
            DeleteResult = Result.Success()
        };
        var cache = new FakeDistributedCache();
        var service = CreateService(inner, cache);

        await service.GetAllAsync();
        var versionBefore = cache.GetStringValue("catalog:product-types:version");

        var mutationResult = await RunMutationAsync(service, mutation);

        mutationResult.IsSuccess.Should().BeTrue();
        var versionAfter = cache.GetStringValue("catalog:product-types:version");
        versionAfter.Should().NotBeNull();
        versionAfter.Should().NotBe(versionBefore);
    }

    [Theory]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task Failed_Mutations_Should_Not_Invalidate_Catalog_Version(string mutation)
    {
        var inner = new ProductTypeServiceFake
        {
            GetAllResult = Result<IReadOnlyList<ProductTypeDto>>.Success([Bread]),
            CreateResult = Result<ProductTypeDto>.Failure("invalid"),
            UpdateResult = Result<ProductTypeDto>.Failure("invalid"),
            DeleteResult = Result.Failure("invalid")
        };
        var cache = new FakeDistributedCache();
        var service = CreateService(inner, cache);

        await service.GetAllAsync();
        var versionBefore = cache.GetStringValue("catalog:product-types:version");

        var mutationResult = await RunMutationAsync(service, mutation);

        mutationResult.IsSuccess.Should().BeFalse();
        cache.GetStringValue("catalog:product-types:version").Should().Be(versionBefore);
    }

    [Fact]
    public async Task SearchByNameAsync_Should_Use_All_Cache_For_Whitespace_Search()
    {
        var inner = new ProductTypeServiceFake
        {
            GetAllResult = Result<IReadOnlyList<ProductTypeDto>>.Success([Bread])
        };
        var cache = new FakeDistributedCache();
        var service = CreateService(inner, cache);

        var searchResult = await service.SearchByNameAsync("   ");
        var allResult = await service.GetAllAsync();

        searchResult.IsSuccess.Should().BeTrue();
        allResult.IsSuccess.Should().BeTrue();
        searchResult.Value.Should().BeEquivalentTo([Bread]);
        inner.GetAllCalls.Should().Be(1);
        inner.SearchCalls.Should().Be(0);
    }

    [Fact]
    public async Task GetByIdAsync_Should_Fail_Open_When_Cache_Throws()
    {
        var inner = new ProductTypeServiceFake
        {
            GetByIdResult = Result<ProductTypeDto>.Success(Bread)
        };
        var service = new CachedProductTypeService(
            inner,
            new CatalogCache(
                new ThrowingDistributedCache(),
                new RedisCacheSettings(true, "rpgeconomy:", 10),
                NullLogger<CatalogCache>.Instance));

        var result = await service.GetByIdAsync(1);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(Bread);
        inner.GetByIdCalls.Should().Be(1);
    }

    private static CachedProductTypeService CreateService(
        ProductTypeServiceFake inner,
        FakeDistributedCache cache) =>
        new(
            inner,
            new CatalogCache(
                cache,
                new RedisCacheSettings(true, "rpgeconomy:", 10),
                NullLogger<CatalogCache>.Instance));

    private static async Task<Result> RunMutationAsync(
        CachedProductTypeService service,
        string mutation) =>
        mutation switch
        {
            "create" => await service.CreateAsync("Bread", "Desc", 10m, 1),
            "update" => await service.UpdateAsync(1, "Bread", "Desc", 10m, 1),
            "delete" => await service.DeleteAsync(1),
            _ => throw new InvalidOperationException($"Unknown mutation: {mutation}")
        };

    private sealed class ProductTypeServiceFake : IProductTypeService
    {
        public Result<ProductTypeDto> GetByIdResult { get; set; } = Result<ProductTypeDto>.Success(Bread);
        public Result<IReadOnlyList<ProductTypeDto>> GetAllResult { get; set; } =
            Result<IReadOnlyList<ProductTypeDto>>.Success([Bread]);
        public Result<IReadOnlyList<ProductTypeDto>> SearchResult { get; set; } =
            Result<IReadOnlyList<ProductTypeDto>>.Success([Bread]);
        public Result<ProductTypeDto> CreateResult { get; set; } = Result<ProductTypeDto>.Success(Bread);
        public Result<ProductTypeDto> UpdateResult { get; set; } = Result<ProductTypeDto>.Success(UpdatedBread);
        public Result DeleteResult { get; set; } = Result.Success();

        public int GetByIdCalls { get; private set; }
        public int GetAllCalls { get; private set; }
        public int SearchCalls { get; private set; }

        public Task<Result<ProductTypeDto>> GetByIdAsync(int id)
        {
            GetByIdCalls++;
            return Task.FromResult(GetByIdResult);
        }

        public Task<Result<IReadOnlyList<ProductTypeDto>>> GetAllAsync()
        {
            GetAllCalls++;
            return Task.FromResult(GetAllResult);
        }

        public Task<Result<IReadOnlyList<ProductTypeDto>>> SearchByNameAsync(string search)
        {
            SearchCalls++;
            return Task.FromResult(SearchResult);
        }

        public Task<Result<ProductTypeDto>> CreateAsync(
            string name,
            string description,
            decimal basePrice,
            double weightPerUnit) =>
            Task.FromResult(CreateResult);

        public Task<Result<ProductTypeDto>> UpdateAsync(
            int id,
            string name,
            string description,
            decimal basePrice,
            double weightPerUnit) =>
            Task.FromResult(UpdateResult);

        public Task<Result> DeleteAsync(int id) => Task.FromResult(DeleteResult);
    }

    private sealed class FakeDistributedCache : IDistributedCache
    {
        private readonly Dictionary<string, byte[]> _items = [];

        public IReadOnlyCollection<string> Keys => _items.Keys.ToList().AsReadOnly();

        public byte[]? Get(string key) =>
            _items.TryGetValue(key, out var value) ? value : null;

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
            Task.FromResult(Get(key));

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
            _items[key] = value;

        public Task SetAsync(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options,
            CancellationToken token = default)
        {
            Set(key, value, options);
            return Task.CompletedTask;
        }

        public void Refresh(string key)
        {
        }

        public Task RefreshAsync(string key, CancellationToken token = default) =>
            Task.CompletedTask;

        public void Remove(string key) =>
            _items.Remove(key);

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            Remove(key);
            return Task.CompletedTask;
        }

        public string? GetStringValue(string key)
        {
            var value = Get(key);
            return value is null ? null : Encoding.UTF8.GetString(value);
        }
    }

    private sealed class ThrowingDistributedCache : IDistributedCache
    {
        public byte[]? Get(string key) =>
            throw new InvalidOperationException("cache unavailable");

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("cache unavailable");

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
            throw new InvalidOperationException("cache unavailable");

        public Task SetAsync(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options,
            CancellationToken token = default) =>
            throw new InvalidOperationException("cache unavailable");

        public void Refresh(string key) =>
            throw new InvalidOperationException("cache unavailable");

        public Task RefreshAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("cache unavailable");

        public void Remove(string key) =>
            throw new InvalidOperationException("cache unavailable");

        public Task RemoveAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("cache unavailable");
    }
}
