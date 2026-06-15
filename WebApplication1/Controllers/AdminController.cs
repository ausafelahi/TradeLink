using System;
using System.Linq;
using System.Web.Mvc;
using WebApplication1.DataAccess;
using WebApplication1.Models.ViewModels;

namespace WebApplication1.Controllers
{
    public class AdminController : Controller
    {
        private TradeLinkEntities db = new TradeLinkEntities();

        private bool IsAdmin()
        {
            return Session["Role"] != null && Session["Role"].ToString() == "Admin";
        }

        public ActionResult Index()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var model = new AdminDashboardViewModel
            {
                TotalProducts = db.Products.Count(),
                TotalOrders = db.Orders.Count(),
                TotalCustomers = db.Users.Count(u => u.Role == "Customer"),
                TotalRevenue = db.Orders
                                   .Where(o => o.OrderStatus != "Cancelled")
                                   .Sum(o => (decimal?)o.TotalAmount) ?? 0,

                RecentOrders = (from o in db.Orders
                                join u in db.Users on o.UserID equals u.UserID
                                orderby o.OrderDate descending
                                select new RecentOrderViewModel
                                {
                                    OrderID = o.OrderID,
                                    OrderNumber = o.OrderNumber,
                                    CustomerName = u.FullName,
                                    TotalAmount = o.TotalAmount,
                                    OrderStatus = o.OrderStatus,
                                    OrderDate = o.OrderDate
                                }).Take(10).ToList()
            };

            return View(model);
        }

        public ActionResult Products(string search)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var query = db.Products.AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.ProductName.Contains(search));

            ViewBag.Categories = db.Categories.ToList();
            ViewBag.Search = search;

            return View(query.OrderBy(p => p.ProductName).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddProduct(Product model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Products.Add(model);
                db.SaveChanges();
                TempData["Success"] = "Product added successfully.";
            }
            else
            {
                TempData["Error"] = "Failed to add product. Check all fields.";
            }

            return RedirectToAction("Products");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditProduct(Product model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var product = db.Products.Find(model.ProductID);
            if (product == null)
            {
                TempData["Error"] = "Product not found.";
                return RedirectToAction("Products");
            }

            product.ProductName = model.ProductName;
            product.Description = model.Description;
            product.Price = model.Price;
            product.StockQuantity = model.StockQuantity;
            product.CategoryID = model.CategoryID;
            product.ProductImage = model.ProductImage;

            db.SaveChanges();
            TempData["Success"] = "Product updated successfully.";
            return RedirectToAction("Products");
        }

        [HttpPost]
        public ActionResult DeleteProduct(int id)
        {
            if (!IsAdmin())
                return Json(new { success = false });

            var product = db.Products.Find(id);
            if (product == null)
                return Json(new { success = false, message = "Product not found." });

            db.Products.Remove(product);
            db.SaveChanges();

            return Json(new { success = true, message = "Product deleted." });
        }

        public ActionResult Categories()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            return View(db.Categories.OrderBy(c => c.CategoryName).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddCategory(string categoryName)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(categoryName))
            {
                TempData["Error"] = "Category name cannot be empty.";
                return RedirectToAction("Categories");
            }

            bool exists = db.Categories.Any(c => c.CategoryName == categoryName);
            if (exists)
            {
                TempData["Error"] = "Category already exists.";
                return RedirectToAction("Categories");
            }

            db.Categories.Add(new Category { CategoryName = categoryName });
            db.SaveChanges();

            TempData["Success"] = "Category added successfully.";
            return RedirectToAction("Categories");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditCategory(int categoryID, string categoryName)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var category = db.Categories.Find(categoryID);
            if (category == null)
            {
                TempData["Error"] = "Category not found.";
                return RedirectToAction("Categories");
            }

            category.CategoryName = categoryName;
            db.SaveChanges();

            TempData["Success"] = "Category updated successfully.";
            return RedirectToAction("Categories");
        }

        [HttpPost]
        public ActionResult DeleteCategory(int id)
        {
            if (!IsAdmin())
                return Json(new { success = false });

            var category = db.Categories.Find(id);
            if (category == null)
                return Json(new { success = false, message = "Category not found." });

            bool hasProducts = db.Products.Any(p => p.CategoryID == id);
            if (hasProducts)
                return Json(new { success = false, message = "Cannot delete. Products exist under this category." });

            db.Categories.Remove(category);
            db.SaveChanges();

            return Json(new { success = true, message = "Category deleted." });
        }

        public ActionResult Orders(string search, string status)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var query = from o in db.Orders
                        join u in db.Users on o.UserID equals u.UserID
                        select new RecentOrderViewModel
                        {
                            OrderID = o.OrderID,
                            OrderNumber = o.OrderNumber,
                            CustomerName = u.FullName,
                            TotalAmount = o.TotalAmount,
                            OrderStatus = o.OrderStatus,
                            OrderDate = o.OrderDate
                        };

            if (!string.IsNullOrEmpty(search))
                query = query.Where(o => o.OrderNumber.Contains(search) ||
                                         o.CustomerName.Contains(search));

            if (!string.IsNullOrEmpty(status))
                query = query.Where(o => o.OrderStatus == status);

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(query.OrderByDescending(o => o.OrderDate).ToList());
        }

        [HttpPost]
        public ActionResult UpdateOrderStatus(int orderID, string status)
        {
            if (!IsAdmin())
                return Json(new { success = false });

            var order = db.Orders.Find(orderID);
            if (order == null)
                return Json(new { success = false, message = "Order not found." });

            order.OrderStatus = status;
            db.SaveChanges();

            return Json(new { success = true, message = "Order status updated to " + status });
        }

        public ActionResult Customers(string search)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var query = db.Users.Where(u => u.Role == "Customer");

            if (!string.IsNullOrEmpty(search))
                query = query.Where(u => u.FullName.Contains(search) ||
                                         u.Email.Contains(search));

            ViewBag.Search = search;
            return View(query.OrderBy(u => u.FullName).ToList());
        }

        public ActionResult Reports()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            int currentYear = DateTime.Now.Year;

            var salesData = db.Orders
                .Where(o => o.OrderDate.Year == currentYear &&
                             o.OrderStatus != "Cancelled")
                .GroupBy(o => o.OrderDate.Month)
                .Select(g => new SalesReportViewModel
                {
                    Month = g.Key,
                    Revenue = g.Sum(o => o.TotalAmount),
                    Orders = g.Count()
                })
                .OrderBy(g => g.Month)
                .ToList();

            var lowStock = db.Products
                .Where(p => p.StockQuantity < 5)
                .OrderBy(p => p.StockQuantity)
                .ToList();

            var topProducts = (from oi in db.OrderItems
                               join p in db.Products on oi.ProductID equals p.ProductID
                               group oi by new { oi.ProductID, p.ProductName } into g
                               orderby g.Sum(x => x.Quantity) descending
                               select new TopProductViewModel
                               {
                                   ProductName = g.Key.ProductName,
                                   TotalSold = g.Sum(x => x.Quantity),
                                   TotalRevenue = g.Sum(x => x.Price * x.Quantity)
                               }).Take(5).ToList();

            ViewBag.SalesData = salesData;
            ViewBag.LowStock = lowStock;
            ViewBag.TopProducts = topProducts;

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