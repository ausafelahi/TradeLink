using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebApplication1.DataAccess;
using WebApplication1.Models;
using WebApplication1.Models.ViewModels;

namespace WebApplication1.Controllers
{
    public class AccountController : Controller
    {
        private TradeLinkEntities db = new TradeLinkEntities();

        [HttpGet]
        public ActionResult Register()
        { 
            if (Session["UserID"] != null)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            bool emailExists = db.Users.Any(u => u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "This email is already registered.");
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                Password = PasswordHelper.HashPassword(model.Password),
                Phone = model.Phone,
                Address = model.Address,
                Role = "Customer",
                CreatedAt = DateTime.Now
            };

            db.Users.Add(user);
            db.SaveChanges();

            var cart = new Cart
            {
                UserID = user.UserID,
                CreatedAt = DateTime.Now
            };
            db.Carts.Add(cart);
            db.SaveChanges();

            Session["UserID"] = user.UserID;
            Session["UserName"] = user.FullName;
            Session["Role"] = user.Role;

            TempData["Success"] = "Account created successfully! Welcome to TradeLink.";
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public ActionResult Login()
        {
            if (Session["UserID"] != null)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            if (!ModelState.IsValid)
                return View(model);

            string hashedPassword = PasswordHelper.HashPassword(model.Password);

            var user = db.Users.FirstOrDefault(u =>
                u.Email == model.Email &&
                u.Password == hashedPassword);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            Session["UserID"] = user.UserID;
            Session["UserName"] = user.FullName;
            Session["Role"] = user.Role;

            if (user.Role == "Admin")
                return RedirectToAction("Index", "Admin");

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            TempData["Success"] = "Welcome back, " + user.FullName + "!";
            return RedirectToAction("Index", "Home");
        }

        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            TempData["Success"] = "You have been logged out successfully.";
            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        public ActionResult Profile()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userID = (int)Session["UserID"];
            var user = db.Users.Find(userID);

            if (user == null)
                return RedirectToAction("Login", "Account");

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Profile(User model)
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userID = (int)Session["UserID"];
            var user = db.Users.Find(userID);

            if (user == null)
                return RedirectToAction("Login", "Account");

            user.FullName = model.FullName;
            user.Phone = model.Phone;
            user.Address = model.Address;

            db.SaveChanges();

            // Update session name
            Session["UserName"] = user.FullName;

            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction("Profile");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}