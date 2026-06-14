using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Controllers;

[Authorize(Policy = "Viewer")]
[Route("api/products")]
public class ProductsController : ApiControllerBase
{
    private readonly AppDbContext _db;

    public ProductsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> List()
    {
        var items = await _db.Products
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Variants.Count))
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> Get(Guid id)
    {
        var p = await _db.Products.Include(x => x.Variants).FirstOrDefaultAsync(x => x.Id == id);
        return p is null ? NotFound() : Ok(new ProductDto(p.Id, p.Name, p.Description, p.Variants.Count));
    }

    [HttpPost]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ProductDto>> Create(CreateProductRequest request)
    {
        var product = new Product
        {
            WorkspaceId = RequireWorkspaceId(),
            Name = request.Name,
            Description = request.Description
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = product.Id },
            new ProductDto(product.Id, product.Name, product.Description, 0));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ProductDto>> Update(Guid id, CreateProductRequest request)
    {
        var p = await _db.Products.FindAsync(id);
        if (p is null) return NotFound();
        p.Name = request.Name;
        p.Description = request.Description;
        p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new ProductDto(p.Id, p.Name, p.Description, p.Variants.Count));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p is null) return NotFound();
        _db.Products.Remove(p);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{productId:guid}/variants")]
    public async Task<ActionResult<List<ProductVariantDto>>> Variants(Guid productId)
    {
        var variants = await _db.ProductVariants
            .Where(v => v.ProductId == productId)
            .Select(v => new ProductVariantDto(v.Id, v.ProductId, v.Name, v.Sku, v.DefaultConfigurationId))
            .ToListAsync();
        return Ok(variants);
    }

    [HttpPost("{productId:guid}/variants")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ProductVariantDto>> CreateVariant(Guid productId, CreateVariantRequest request)
    {
        if (!await _db.Products.AnyAsync(p => p.Id == productId)) return NotFound();
        var variant = new ProductVariant { ProductId = productId, Name = request.Name, Sku = request.Sku };
        _db.ProductVariants.Add(variant);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Variants), new { productId },
            new ProductVariantDto(variant.Id, variant.ProductId, variant.Name, variant.Sku, null));
    }

    [HttpPut("variants/{variantId:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ProductVariantDto>> UpdateVariant(Guid variantId, UpdateVariantRequest request)
    {
        var variant = await _db.ProductVariants.FindAsync(variantId);
        if (variant is null) return NotFound();
        variant.Name = request.Name;
        variant.Sku = request.Sku;
        variant.DefaultConfigurationId = request.DefaultConfigurationId;
        await _db.SaveChangesAsync();
        return Ok(new ProductVariantDto(variant.Id, variant.ProductId, variant.Name, variant.Sku, variant.DefaultConfigurationId));
    }

    [HttpDelete("variants/{variantId:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> DeleteVariant(Guid variantId)
    {
        var variant = await _db.ProductVariants.FindAsync(variantId);
        if (variant is null) return NotFound();
        _db.ProductVariants.Remove(variant);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
