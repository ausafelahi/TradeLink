using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using WebApplication1.DataAccess;
using WebApplication1.Models.ViewModels;

namespace WebApplication1.Controllers
{
    public class CartController : Controller
    {
        private TradeLinkEntities db = new TradeLinkEntities();

        public ActionResult Index()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userID = (int)Session["UserID"];
            var model = GetCartViewModel(userID);

            return View(model);
        }

        [HttpPost]
        public ActionResult AddToCart(int productID, int quantity = 1)
        {
            if (Session["UserID"] == null)
                return Json(new { success = false, message = "Please login to add items to cart." });

            int userID = (int)Session["UserID"];

            var cart = db.Carts.FirstOrDefault(c => c.UserID == userID);
            if (cart == null)
            {
                cart = new Cart { UserID = userID, CreatedAt = System.DateTime.Now };
                db.Carts.Add(cart);
                db.SaveChanges();
            }

            var product = db.Products.Find(productID);
            if (product == null)
                return Json(new { success = false, message = "Product not found." });

            if (product.StockQuantity < quantity)
                return Json(new { success = false, message = "Not enough stock available." });

            var existingItem = db.CartItems
                .FirstOrDefault(ci => ci.CartID == cart.CartID &&
                                      ci.ProductID == productID);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                var cartItem = new CartItem
                {
                    CartID = cart.CartID,
                    ProductID = productID,
                    Quantity = quantity
                };
                db.CartItems.Add(cartItem);
            }

            db.SaveChanges();

            int cartCount = db.CartItems
                .Where(ci => ci.CartID == cart.CartID)
                .Sum(ci => (int?)ci.Quantity) ?? 0;

            return Json(new { success = true, message = "Item added to cart!", cartCount = cartCount });
        }

        [HttpPost]
        public ActionResult UpdateQuantity(int cartItemID, int quantity)
        {
            if (Session["UserID"] == null)
                return Json(new { success = false, message = "Session expired." });

            if (quantity < 1)
                return Json(new { success = false, message = "Quantity must be at least 1." });

            int userID = (int)Session["UserID"];
            var cart = db.Carts.FirstOrDefault(c => c.UserID == userID);
            var cartItem = db.CartItems
                .FirstOrDefault(ci => ci.CartItemID == cartItemID &&
                                      ci.CartID == cart.CartID);

            if (cartItem == null)
                return Json(new { success = false, message = "Item not found." });

            var product = db.Products.Find(cartItem.ProductID);
            if (product.StockQuantity < quantity)
                return Json(new { success = false, message = "Not enough stock available." });

            cartItem.Quantity = quantity;
            db.SaveChanges();

            var model = GetCartViewModel(userID);

            return Json(new
            {
                success = true,
                subtotal = cartItem.Quantity * product.Price,
                cartTotal = model.Subtotal,
                tax = model.Tax,
                grandTotal = model.GrandTotal,
                cartCount = model.Items.Sum(i => i.Quantity)
            });
        }

        [HttpPost]
        public ActionResult RemoveItem(int cartItemID)
        {
            if (Session["UserID"] == null)
                return Json(new { success = false, message = "Session expired." });

            int userID = (int)Session["UserID"];
            var cart = db.Carts.FirstOrDefault(c => c.UserID == userID);
            var cartItem = db.CartItems
                .FirstOrDefault(ci => ci.CartItemID == cartItemID &&
                                      ci.CartID == cart.CartID);

            if (cartItem == null)
                return Json(new { success = false, message = "Item not found." });

            db.CartItems.Remove(cartItem);
            db.SaveChanges();

            var model = GetCartViewModel(userID);

            return Json(new
            {
                success = true,
                message = "Item removed.",
                cartTotal = model.Subtotal,
                tax = model.Tax,
                grandTotal = model.GrandTotal,
                cartCount = model.Items.Sum(i => i.Quantity),
                isEmpty = model.Items.Count == 0
            });
        }

        public ActionResult Count()
        {
            if (Session["UserID"] == null)
                return Json(new { count = 0 }, JsonRequestBehavior.AllowGet);

            int userID = (int)Session["UserID"];
            var cart = db.Carts.FirstOrDefault(c => c.UserID == userID);

            if (cart == null)
                return Json(new { count = 0 }, JsonRequestBehavior.AllowGet);

            int count = db.CartItems
                .Where(ci => ci.CartID == cart.CartID)
                .Sum(ci => (int?)ci.Quantity) ?? 0;

            return Json(new { count = count }, JsonRequestBehavior.AllowGet);
        }

        private CartViewModel GetCartViewModel(int userID)
        {
            var cart = db.Carts.FirstOrDefault(c => c.UserID == userID);

            if (cart == null)
                return new CartViewModel();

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

            return new CartViewModel { Items = items };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}