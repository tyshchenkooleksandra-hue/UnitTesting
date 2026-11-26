using Microsoft.EntityFrameworkCore;
using ShoppingSystemWeb.Data;
using ShoppingSystemWeb.Models;

namespace ShoppingSystemWeb.Services
{
    public class ProductRepository : IProductRepository
    {
        private readonly ShoppingSystemWebContext _context;

        public ProductRepository(ShoppingSystemWebContext context)
        {
            _context = context;
        }

        public Task<PaginatedList<Product>> GetPageAsync(string? searchString, int pageNumber, int pageSize)
        {
            IQueryable<Product> products = _context.Product;

            if (!string.IsNullOrEmpty(searchString))
            {
                products = products.Where(s => s.Title!.Contains(searchString) || s.Category!.Contains(searchString));
            }

            return PaginatedList<Product>.CreateAsync(products.OrderBy(p => p.Id).AsNoTracking(), pageNumber, pageSize);
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            return await _context.Product.FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task AddAsync(Product product)
        {
            _context.Add(product);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Product product)
        {
            _context.Update(product);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var product = await _context.Product.FindAsync(id);
            if (product != null)
            {
                _context.Product.Remove(product);
                await _context.SaveChangesAsync();
            }
        }

        public bool Exists(int id)
        {
            return _context.Product.Any(e => e.Id == id);
        }
    }
}
