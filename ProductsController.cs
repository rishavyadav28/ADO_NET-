using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Caching.Memory;
using ADO_NET_Data_Service.Data;
using ADO_NET_Data_Service.Models;
using ADO_NET_Data_Service.Repositories;

namespace ADO_NET_Data_Service.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private const string ProductsCacheKey = "products-all";
    private readonly IProductRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly CacheSettings _cacheSettings;

    public ProductsController(
        IProductRepository repository,
        IMemoryCache cache,
        IOptions<CacheSettings> cacheSettings)
    {
        _repository = repository;
        _cache = cache;
        _cacheSettings = cacheSettings.Value;
    }

    // Cached read-heavy endpoint uses the disconnected DataSet method.
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (!_cache.TryGetValue(ProductsCacheKey, out IReadOnlyList<Product>? products))
        {
            products = await _repository.GetAllDisconnectedAsync();
            _cache.Set(ProductsCacheKey, products,
                TimeSpan.FromMinutes(Math.Max(1, _cacheSettings.ProductsExpirationMinutes)));
        }

        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _repository.GetByIdAsync(id);
        return product is null ? NotFound(new { message = "Product not found." }) : Ok(product);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.Name) || product.Price < 0 || product.Stock < 0)
            return BadRequest(new { message = "Provide a name, non-negative price and stock." });

        var id = await _repository.CreateAsync(product);
        _cache.Remove(ProductsCacheKey);
        product.ProductId = id;
        return CreatedAtAction(nameof(GetById), new { id }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Product product)
    {
        if (id != product.ProductId)
            return BadRequest(new { message = "Route id and ProductId must match." });
        if (string.IsNullOrWhiteSpace(product.Name) || product.Price < 0 || product.Stock < 0)
            return BadRequest(new { message = "Invalid product data." });

        if (!await _repository.UpdateAsync(product))
            return NotFound(new { message = "Product not found." });

        _cache.Remove(ProductsCacheKey);
        return Ok(product);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _repository.DeleteAsync(id))
            return NotFound(new { message = "Product not found." });

        _cache.Remove(ProductsCacheKey);
        return Ok(new { message = "Product deleted." });
    }
}
