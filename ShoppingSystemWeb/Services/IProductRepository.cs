using ShoppingSystemWeb.Models;

namespace ShoppingSystemWeb.Services
{
    /// <summary>
    /// Abstraction over product storage, so the controller can be unit-tested
    /// with a mock instead of a real database.
    /// </summary>
    public interface IProductRepository
    {
        Task<PaginatedList<Product>> GetPageAsync(string? searchString, int pageNumber, int pageSize);
        Task<Product?> GetByIdAsync(int id);
        Task AddAsync(Product product);
        Task UpdateAsync(Product product);
        Task DeleteAsync(int id);
        bool Exists(int id);
    }
}
