using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>Product/material master data management.</summary>
public interface IProductService
{
    Task<IReadOnlyList<Product>> GetAllAsync(bool activeOnly = false, string? search = null);
    Task<Product?> GetByIdAsync(int id);
    Task<Product> CreateAsync(Product product);
    Task UpdateAsync(Product product);
    Task SetActiveAsync(int id, bool isActive);

    /// <summary>Soft-deletes the product (GxP records are never physically removed).</summary>
    Task DeleteAsync(int id);
    Task<Product?> GetActiveSpecProductAsync(int id);
}
