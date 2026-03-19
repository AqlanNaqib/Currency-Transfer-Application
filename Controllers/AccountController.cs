using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Currency_Transfer_Application.Data;
using Currency_Transfer_Application.Models;
using System.Security.Cryptography;
using System.Text;

namespace Currency_Transfer_Application.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Email and password are required";
                return View();
            }

            string hashedPassword = HashPassword(password);

            var customer = await _context.Customer
               .FirstOrDefaultAsync(c => c.Email == email && c.password_hash == hashedPassword);

            if (customer != null)
            {
                HttpContext.Session.SetInt32("CustomerId", customer.Customer_ID);
                HttpContext.Session.SetString("CustomerName", customer.FirstName);
                return RedirectToAction("Dashboard", "Home");
            }

            ViewBag.Error = "Invalid email or password";
            return View();
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(Customer customer, string password)
        {
            // Exclude fields that aren't in the registration form
            ModelState.Remove("password_hash");
            ModelState.Remove("status");
            ModelState.Remove("created_at");

            if (!ModelState.IsValid)
            {
                ViewBag.Error = "Please fill in all required fields correctly.";
                return View(customer);
            }

            if (string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Password is required";
                return View(customer);
            }

            var existingCustomer = await _context.Customer
                .FirstOrDefaultAsync(c => c.Email == customer.Email);
            if (existingCustomer != null)
            {
                ViewBag.Error = "Email already registered";
                return View(customer);
            }

            customer.password_hash = HashPassword(password);
            customer.status = "active";
            customer.created_at = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            _context.Add(customer);
            await _context.SaveChangesAsync();

            HttpContext.Session.SetInt32("CustomerId", customer.Customer_ID);
            HttpContext.Session.SetString("CustomerName", customer.FirstName);
            return RedirectToAction("Dashboard", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        // Helper: hash password using SHA256
        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}