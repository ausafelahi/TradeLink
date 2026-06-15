using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using WebApplication1.DataAccess;

namespace WebApplication1.Controllers
{
    public class HomeController : Controller
    {
        private TradeLinkEntities db = new TradeLinkEntities();

        public ActionResult Index()
        { 
            var featuredProducts = db.Products
                .Where(p => p.StockQuantity > 0)
                .OrderByDescending(p => p.ProductID)
                .Take(8)
                .ToList();

            var categories = db.Categories.ToList();

            ViewBag.FeaturedProducts = featuredProducts;
            ViewBag.Categories = categories;

            return View();
        }

        public ActionResult About()
        {
            return View();
        }

        public ActionResult Contact()
        {
            return View();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}