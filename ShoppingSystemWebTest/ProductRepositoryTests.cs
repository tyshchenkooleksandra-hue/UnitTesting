using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using ShoppingSystemWeb.Data;
using ShoppingSystemWeb.Models;
using ShoppingSystemWeb.Services;

namespace ShoppingSystemWebTest
{
    /// <summary>
    /// CRUD tests against a database: EF Core InMemory provider,
    /// a fresh database for every test.
    /// </summary>
    [TestFixture]
    public class ProductRepositoryTests
    {
        private DbContextOptions<ShoppingSystemWebContext> _options;

        [SetUp]
        public void SetUp()
        {
            _options = new DbContextOptionsBuilder<ShoppingSystemWebContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            using var context = new ShoppingSystemWebContext(_options);
            context.Product.AddRange(
                new Product { Id = 1, Title = "Oat cakes", Category = "Grosary", ExpiredDate = new DateTime(2022, 7, 1), Price = 48.60M },
                new Product { Id = 2, Title = "Milk", Category = "Milk food", ExpiredDate = new DateTime(2022, 6, 1), Price = 25.20M },
                new Product { Id = 3, Title = "Butter", Category = "Milk food", ExpiredDate = new DateTime(2022, 4, 1), Price = 30.80M },
                new Product { Id = 4, Title = "Cheese", Category = "Milk food", ExpiredDate = new DateTime(2022, 5, 1), Price = 40.50M });
            context.SaveChanges();
        }

        private ShoppingSystemWebContext NewContext() => new ShoppingSystemWebContext(_options);

        // ---------- Create ----------

        [Test]
        public async Task AddAsync_SavesProductToDatabase()
        {
            using (var context = NewContext())
            {
                await new ProductRepository(context).AddAsync(new Product
                {
                    Title = "Yogurt",
                    Category = "Milk food",
                    ExpiredDate = new DateTime(2022, 8, 1),
                    Price = 19.99M
                });
            }

            using (var context = NewContext())
            {
                Assert.That(context.Product.Count(), Is.EqualTo(5));
                var saved = context.Product.Single(p => p.Title == "Yogurt");
                Assert.That(saved.Price, Is.EqualTo(19.99M));
                Assert.That(saved.Id, Is.GreaterThan(0));
            }
        }

        // ---------- Read ----------

        [Test]
        public async Task GetByIdAsync_ExistingId_ReturnsProduct()
        {
            using var context = NewContext();

            var product = await new ProductRepository(context).GetByIdAsync(2);

            Assert.That(product, Is.Not.Null);
            Assert.That(product.Title, Is.EqualTo("Milk"));
        }

        [Test]
        public async Task GetByIdAsync_UnknownId_ReturnsNull()
        {
            using var context = NewContext();

            Assert.That(await new ProductRepository(context).GetByIdAsync(100), Is.Null);
        }

        [Test]
        public async Task GetPageAsync_ReturnsFirstPageAndPagingInfo()
        {
            using var context = NewContext();

            var page = await new ProductRepository(context).GetPageAsync(null, 1, 3);

            Assert.That(page.Select(p => p.Id), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(page.TotalPages, Is.EqualTo(2));
            Assert.That(page.HasPreviousPage, Is.False);
            Assert.That(page.HasNextPage, Is.True);
        }

        [Test]
        public async Task GetPageAsync_SecondPage_ReturnsRemainingProducts()
        {
            using var context = NewContext();

            var page = await new ProductRepository(context).GetPageAsync(null, 2, 3);

            Assert.That(page.Select(p => p.Id), Is.EqualTo(new[] { 4 }));
            Assert.That(page.HasPreviousPage, Is.True);
            Assert.That(page.HasNextPage, Is.False);
        }

        [Test]
        public async Task GetPageAsync_SearchByCategory_FiltersProducts()
        {
            using var context = NewContext();

            var page = await new ProductRepository(context).GetPageAsync("Milk food", 1, 10);

            Assert.That(page.Select(p => p.Title), Is.EquivalentTo(new[] { "Milk", "Butter", "Cheese" }));
        }

        [Test]
        public async Task GetPageAsync_SearchByTitle_FiltersProducts()
        {
            using var context = NewContext();

            var page = await new ProductRepository(context).GetPageAsync("Oat", 1, 10);

            Assert.That(page.Single().Title, Is.EqualTo("Oat cakes"));
        }

        // ---------- Update ----------

        [Test]
        public async Task UpdateAsync_ChangesProductInDatabase()
        {
            using (var context = NewContext())
            {
                await new ProductRepository(context).UpdateAsync(new Product
                {
                    Id = 3,
                    Title = "Butter 82%",
                    Category = "Milk food",
                    ExpiredDate = new DateTime(2022, 4, 1),
                    Price = 35M
                });
            }

            using (var context = NewContext())
            {
                var updated = context.Product.Single(p => p.Id == 3);
                Assert.That(updated.Title, Is.EqualTo("Butter 82%"));
                Assert.That(updated.Price, Is.EqualTo(35M));
            }
        }

        // ---------- Delete ----------

        [Test]
        public async Task DeleteAsync_RemovesProductFromDatabase()
        {
            using (var context = NewContext())
            {
                await new ProductRepository(context).DeleteAsync(1);
            }

            using (var context = NewContext())
            {
                Assert.That(context.Product.Count(), Is.EqualTo(3));
                Assert.That(context.Product.Any(p => p.Id == 1), Is.False);
            }
        }

        [Test]
        public async Task DeleteAsync_UnknownId_DoesNothing()
        {
            using (var context = NewContext())
            {
                await new ProductRepository(context).DeleteAsync(100);
            }

            using (var context = NewContext())
            {
                Assert.That(context.Product.Count(), Is.EqualTo(4));
            }
        }

        // ---------- Exists ----------

        [Test]
        public void Exists_ReturnsTrueOnlyForStoredProducts()
        {
            using var context = NewContext();
            var repository = new ProductRepository(context);

            Assert.That(repository.Exists(4), Is.True);
            Assert.That(repository.Exists(100), Is.False);
        }
    }
}
