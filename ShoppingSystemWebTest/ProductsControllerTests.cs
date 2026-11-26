using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using ShoppingSystemWeb.Controllers;
using ShoppingSystemWeb.Models;
using ShoppingSystemWeb.Services;

namespace ShoppingSystemWebTest
{
    /// <summary>
    /// Unit tests of ProductsController. The database is replaced by a Moq mock
    /// of IProductRepository, so only the controller logic is tested.
    /// </summary>
    [TestFixture]
    public class ProductsControllerTests
    {
        private Mock<IProductRepository> _repository;
        private ProductsController _controller;

        [SetUp]
        public void SetUp()
        {
            _repository = new Mock<IProductRepository>();
            _controller = new ProductsController(_repository.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
        }

        private static Product MakeProduct(int id = 1) => new Product
        {
            Id = id,
            Title = "Cheese",
            Category = "Milk food",
            ExpiredDate = new DateTime(2022, 5, 1),
            Price = 40.5M
        };

        // ---------- Index ----------

        [Test]
        public async Task Index_ReturnsViewWithPageFromRepository()
        {
            var page = new PaginatedList<Product>(new List<Product> { MakeProduct(1), MakeProduct(2) }, 2, 1, ProductsController.PageSize);
            _repository.Setup(r => r.GetPageAsync("milk", 1, ProductsController.PageSize)).ReturnsAsync(page);

            var result = await _controller.Index(null, "milk");

            var view = result as ViewResult;
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Model, Is.SameAs(page));
            _repository.Verify(r => r.GetPageAsync("milk", 1, ProductsController.PageSize), Times.Once);
        }

        [Test]
        public async Task Index_PassesRequestedPageNumber()
        {
            _repository.Setup(r => r.GetPageAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>()))
                .ReturnsAsync(new PaginatedList<Product>(new List<Product>(), 0, 2, ProductsController.PageSize));

            await _controller.Index(2, null);

            _repository.Verify(r => r.GetPageAsync(null, 2, ProductsController.PageSize), Times.Once);
        }

        // ---------- Details ----------

        [Test]
        public async Task Details_NullId_ReturnsNotFound()
        {
            var result = await _controller.Details(null);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
            _repository.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task Details_UnknownId_ReturnsNotFound()
        {
            _repository.Setup(r => r.GetByIdAsync(42)).ReturnsAsync((Product)null);

            var result = await _controller.Details(42);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task Details_ExistingId_ReturnsViewWithProduct()
        {
            var product = MakeProduct(5);
            _repository.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(product);

            var result = await _controller.Details(5);

            var view = result as ViewResult;
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Model, Is.SameAs(product));
        }

        // ---------- Create ----------

        [Test]
        public void Create_Get_ReturnsView()
        {
            var result = _controller.Create();

            Assert.That(result, Is.InstanceOf<ViewResult>());
        }

        [Test]
        public async Task Create_ValidModel_AddsProductAndRedirectsToIndex()
        {
            var product = MakeProduct();

            var result = await _controller.Create(product);

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect.ActionName, Is.EqualTo(nameof(ProductsController.Index)));
            _repository.Verify(r => r.AddAsync(product), Times.Once);
        }

        [Test]
        public async Task Create_InvalidModel_ReturnsViewAndDoesNotSave()
        {
            var product = MakeProduct();
            _controller.ModelState.AddModelError("Title", "Required");

            var result = await _controller.Create(product);

            var view = result as ViewResult;
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Model, Is.SameAs(product));
            _repository.Verify(r => r.AddAsync(It.IsAny<Product>()), Times.Never);
        }

        // ---------- Edit ----------

        [Test]
        public async Task Edit_Get_NullId_ReturnsNotFound()
        {
            Assert.That(await _controller.Edit(null), Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task Edit_Get_UnknownId_ReturnsNotFound()
        {
            _repository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync((Product)null);

            Assert.That(await _controller.Edit(7), Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task Edit_Get_ExistingId_ReturnsViewWithProduct()
        {
            var product = MakeProduct(3);
            _repository.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(product);

            var view = await _controller.Edit(3) as ViewResult;

            Assert.That(view, Is.Not.Null);
            Assert.That(view.Model, Is.SameAs(product));
        }

        [Test]
        public async Task Edit_Post_IdMismatch_ReturnsNotFound()
        {
            var result = await _controller.Edit(2, MakeProduct(1));

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
            _repository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Never);
        }

        [Test]
        public async Task Edit_Post_ValidModel_UpdatesAndRedirects()
        {
            var product = MakeProduct(1);

            var result = await _controller.Edit(1, product);

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(ProductsController.Index)));
            _repository.Verify(r => r.UpdateAsync(product), Times.Once);
        }

        [Test]
        public async Task Edit_Post_InvalidModel_ReturnsViewAndDoesNotUpdate()
        {
            var product = MakeProduct(1);
            _controller.ModelState.AddModelError("Price", "Out of range");

            var view = await _controller.Edit(1, product) as ViewResult;

            Assert.That(view, Is.Not.Null);
            Assert.That(view.Model, Is.SameAs(product));
            _repository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Never);
        }

        [Test]
        public async Task Edit_Post_ConcurrencyAndProductDeleted_ReturnsNotFound()
        {
            var product = MakeProduct(1);
            _repository.Setup(r => r.UpdateAsync(product)).ThrowsAsync(new DbUpdateConcurrencyException());
            _repository.Setup(r => r.Exists(1)).Returns(false);

            var result = await _controller.Edit(1, product);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void Edit_Post_ConcurrencyAndProductExists_Rethrows()
        {
            var product = MakeProduct(1);
            _repository.Setup(r => r.UpdateAsync(product)).ThrowsAsync(new DbUpdateConcurrencyException());
            _repository.Setup(r => r.Exists(1)).Returns(true);

            Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => _controller.Edit(1, product));
        }

        // ---------- Delete ----------

        [Test]
        public async Task Delete_Get_NullId_ReturnsNotFound()
        {
            Assert.That(await _controller.Delete(null), Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task Delete_Get_UnknownId_ReturnsNotFound()
        {
            _repository.Setup(r => r.GetByIdAsync(9)).ReturnsAsync((Product)null);

            Assert.That(await _controller.Delete(9), Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task Delete_Get_ExistingId_ReturnsViewWithProduct()
        {
            var product = MakeProduct(4);
            _repository.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(product);

            var view = await _controller.Delete(4) as ViewResult;

            Assert.That(view, Is.Not.Null);
            Assert.That(view.Model, Is.SameAs(product));
        }

        [Test]
        public async Task DeleteConfirmed_DeletesAndRedirectsToIndex()
        {
            var result = await _controller.DeleteConfirmed(4);

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(ProductsController.Index)));
            _repository.Verify(r => r.DeleteAsync(4), Times.Once);
        }
    }
}
