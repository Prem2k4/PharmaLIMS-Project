using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class ProductService : IProductService
{
    private readonly IUnitOfWork _uow;

    public ProductService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<Product>> GetAllAsync(bool activeOnly = false, string? search = null)
    {
        var q = _uow.Products.Query().AsNoTracking();
        if (activeOnly) q = q.Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => p.Code.Contains(search) || p.Name.Contains(search));
        return await q.OrderBy(p => p.Code).ToListAsync();
    }

    public Task<Product?> GetByIdAsync(int id)
        => _uow.Products.Query()
            .Include(p => p.Specifications).ThenInclude(s => s.Limits).ThenInclude(l => l.TestMaster)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Product> CreateAsync(Product product)
    {
        if (await _uow.Products.AnyAsync(p => p.Code == product.Code))
            throw new LimsException($"Product code '{product.Code}' already exists.");
        await _uow.Products.AddAsync(product);
        await _uow.SaveChangesAsync();
        return product;
    }

    public async Task UpdateAsync(Product product)
    {
        _uow.Products.Update(product);
        await _uow.SaveChangesAsync();
    }

    public async Task SetActiveAsync(int id, bool isActive)
    {
        var product = await _uow.Products.GetByIdAsync(id)
            ?? throw new LimsException("Product not found.");
        product.IsActive = isActive;
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var product = await _uow.Products.GetByIdAsync(id)
            ?? throw new LimsException("Product not found.");
        if (await _uow.Samples.AnyAsync(s => s.ProductId == id))
            throw new LimsException("Cannot delete a product that has samples. Deactivate it instead.");
        _uow.Products.Remove(product);
        await _uow.SaveChangesAsync();
    }

    public Task<Product?> GetActiveSpecProductAsync(int id)
        => _uow.Products.Query()
            .Include(p => p.Specifications.Where(s => s.Status == SpecificationStatus.Active))
            .ThenInclude(s => s.Limits).ThenInclude(l => l.TestMaster)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
}
