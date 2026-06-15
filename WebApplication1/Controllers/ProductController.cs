using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using WebApplication1.DataAccess;
using WebApplication1.Models.ViewModels;

namespace WebApplication1.Controllers
{
    public class ProductController : Controller
    {
        private TradeLinkEntities db = new TradeLinkEntities();

        public ActionResult Index(string search, int? categoryID, decimal? minPrice, decimal? maxPrice)
        {
            var query = db.Products.Where(p => p.StockQuantity >= 0);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.ProductName.Contains(search) ||
                                         p.Description.Contains(search));

            if (categoryID.HasValue && categoryID.Value > 0)
                query = query.Where(p => p.CategoryID == categoryID.Value);

            if (minPrice.HasValue)
                query = query.Where(p => p.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(p => p.Price <= maxPrice.Value);

            var model = new ProductListViewModel
            {
                Products = query.OrderBy(p => p.ProductName).ToList(),
                Categories = db.Categories.ToList(),
                SearchTerm = search,
                CategoryID = categoryID,
                MinPrice = minPrice,
                MaxPrice = maxPrice
            };

            return View(model);
        }

        public ActionResult Details(int id)
        {
            var product = db.Products.Find(id);

            if (product == null)
                return HttpNotFound();

            ViewBag.RelatedProducts = db.Products
                .Where(p => p.CategoryID == product.CategoryID &&
                             p.ProductID != product.ProductID)
                .Take(4)
                .ToList();

            return View(product);
        }

        public ActionResult Search(string term)
        {
            if (string.IsNullOrEmpty(term))
                return Json(new { }, JsonRequestBehavior.AllowGet);

            var results = db.Products
                .Where(p => p.ProductName.Contains(term) && p.StockQuantity > 0)
                .Select(p => new
                {
                    p.ProductID,
                    p.ProductName,
                    p.Price,
                    p.ProductImage
                })
                .Take(6)
                .ToList();

            return Json(results, JsonRequestBehavior.AllowGet);
        }

        public ActionResult ByCategory(int id)
        {
            var category = db.Categories.Find(id);

            if (category == null)
                return HttpNotFound();

            var model = new ProductListViewModel
            {
                Products = db.Products
                               .Where(p => p.CategoryID == id)
                               .OrderBy(p => p.ProductName)
                               .ToList(),
                Categories = db.Categories.ToList(),
                CategoryID = id
            };

            ViewBag.CategoryName = category.CategoryName;
            return View("Index", model);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}