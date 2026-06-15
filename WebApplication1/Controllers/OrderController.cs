using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using WebApplication1.DataAccess;
using WebApplication1.Models.ViewModels;

namespace WebApplication1.Controllers
{
    public class OrderController : Controller
    {
        private TradeLinkEntities db = new TradeLinkEntities();

        [HttpGet]
        public ActionResult Checkout()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userID = (int)Session["UserID"];

            var cart = db.Carts.FirstOrDefault(c => c.UserID == userID);
            if (cart == null || !db.CartItems.Any(ci => ci.CartID == cart.CartID))
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            var items = (from ci in db.CartItems
                         join p in db.Products on ci.ProductID equals p.ProductID
                         where ci.CartID == cart.CartID
                         select new CartItemViewModel
                         {
                             CartItemID = ci.CartItemID,
                             ProductID = p.ProductID,
                             ProductName = p.ProductName,
                             ProductImage = p.ProductImage,
                             Price = p.Price,
                             Quantity = ci.Quantity
                         }).ToList();

            decimal subtotal = items.Sum(i => i.Price * i.Quantity);
            decimal tax = subtotal * 0.16m;
            decimal grandTotal = subtotal + tax;

            var user = db.Users.Find(userID);

            var model = new CheckoutViewModel
            {
                FullName = user.FullName,
                ShippingAddress = user.Address ?? "",
                Phone = user.Phone ?? "",
                City = "",
                Items = items,
                Subtotal = subtotal,
                Tax = tax,
                GrandTotal = grandTotal
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(CheckoutViewModel model)
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userID = (int)Session["UserID"];

            if (!ModelState.IsValid)
            {
                var cart2 = db.Carts.FirstOrDefault(c => c.UserID == userID);
                var items2 = (from ci in db.CartItems
                              join p in db.Products on ci.ProductID equals p.ProductID
                              where ci.CartID == cart2.CartID
                              select new CartItemViewModel
                              {
                                  CartItemID = ci.CartItemID,
                                  ProductID = p.ProductID,
                                  ProductName = p.ProductName,
                                  ProductImage = p.ProductImage,
                                  Price = p.Price,
                                  Quantity = ci.Quantity
                              }).ToList();

                model.Items = items2;
                model.Subtotal = items2.Sum(i => i.Price * i.Quantity);
                model.Tax = model.Subtotal * 0.16m;
                model.GrandTotal = model.Subtotal + model.Tax;
                return View(model);
            }

            var cart = db.Carts.FirstOrDefault(c => c.UserID == userID);
            if (cart == null)
            {
                TempData["Error"] = "Cart not found.";
                return RedirectToAction("Index", "Cart");
            }

            var cartItems = (from ci in db.CartItems
                             join p in db.Products on ci.ProductID equals p.ProductID
                             where ci.CartID == cart.CartID
                             select new { ci, p }).ToList();

            if (!cartItems.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            decimal subtotal = cartItems.Sum(x => x.p.Price * x.ci.Quantity);
            decimal tax = subtotal * 0.16m;
            decimal grandTotal = subtotal + tax;

            string orderNumber = "TL-" + DateTime.Now.Year +
                                 new Random().Next(1000, 9999).ToString();

            var order = new Order
            {
                UserID = userID,
                OrderDate = DateTime.Now,
                TotalAmount = grandTotal,
                OrderStatus = "Pending",
                ShippingAddress = model.FullName + ", " +
                                  model.ShippingAddress + ", " +
                                  model.City + " | Phone: " + model.Phone,
                OrderNumber = orderNumber
            };

            db.Orders.Add(order);
            db.SaveChanges();

            foreach (var item in cartItems)
            {
                var orderItem = new OrderItem
                {
                    OrderID = order.OrderID,
                    ProductID = item.p.ProductID,
                    Quantity = item.ci.Quantity,
                    Price = item.p.Price
                };
                db.OrderItems.Add(orderItem);

                var product = db.Products.Find(item.p.ProductID);
                product.StockQuantity -= item.ci.Quantity;
            }

            db.CartItems.RemoveRange(
                db.CartItems.Where(ci => ci.CartID == cart.CartID)
            );

            db.SaveChanges();

            TempData["OrderNumber"] = orderNumber;
            TempData["GrandTotal"] = grandTotal;
            return RedirectToAction("Confirmation");
        }

        public ActionResult Confirmation()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            if (TempData["OrderNumber"] == null)
                return RedirectToAction("Index", "Home");

            ViewBag.OrderNumber = TempData["OrderNumber"];
            ViewBag.GrandTotal = TempData["GrandTotal"];

            return View();
        }

        public ActionResult History()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userID = (int)Session["UserID"];

            var orders = db.Orders
                .Where(o => o.UserID == userID)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }

        public ActionResult Details(int id)
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userID = (int)Session["UserID"];

            var order = db.Orders
                .FirstOrDefault(o => o.OrderID == id && o.UserID == userID);

            if (order == null)
                return HttpNotFound();

            var orderItems = (from oi in db.OrderItems
                              join p in db.Products on oi.ProductID equals p.ProductID
                              where oi.OrderID == id
                              select new CartItemViewModel
                              {
                                  ProductID = p.ProductID,
                                  ProductName = p.ProductName,
                                  ProductImage = p.ProductImage,
                                  Price = oi.Price,
                                  Quantity = oi.Quantity
                              }).ToList();

            ViewBag.OrderItems = orderItems;
            return View(order);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}