using Currency_Transfer_Application.Data;
using Currency_Transfer_Application.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Currency_Transfer_Application.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Landing page (public)
        public IActionResult Index()
        {
            return View();
        }

        // Dashboard (after login)
        public async Task<IActionResult> Dashboard()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            var customer = await _context.Customer.FindAsync(customerId);
            if (customer?.status == "suspended")
                return RedirectToAction("Suspended");

            ViewBag.CustomerName = customer?.FirstName ?? "User";

            var accounts = await _context.CurrencyAccount
                .Where(a => a.customer_ID == customerId)
                .ToListAsync();

            var transactions = await _context.Transaction
                .Where(t => t.customer_ID == customerId)
                .OrderByDescending(t => t.created_at)
                .Take(5)
                .ToListAsync();

            ViewBag.Accounts = accounts;
            ViewBag.Transactions = transactions;

            return View();
        }

        // Page for suspended customers
        public async Task<IActionResult> Suspended()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            var customer = await _context.Customer.FindAsync(customerId);
            if (customer?.status != "suspended")
                return RedirectToAction("Dashboard");

            // Load transactions that can be refunded (pending or already requested)
            var refundableTransactions = await _context.Transaction
                .Where(t => t.customer_ID == customerId && (t.status == "pending" || t.status == "refund_pending" || t.status == "refund_rejected"))
                .ToListAsync();

            ViewBag.RefundableTransactions = refundableTransactions;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadProof(IFormFile proofFile)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            var customer = await _context.Customer.FindAsync(customerId);
            if (customer?.status != "suspended")
                return RedirectToAction("Dashboard");

            if (proofFile == null || proofFile.Length == 0)
            {
                TempData["Error"] = "Please select a valid file.";
                return RedirectToAction("Suspended");
            }

            // Validate file type
            var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
            var fileExtension = Path.GetExtension(proofFile.FileName).ToLower();
            if (!allowedExtensions.Contains(fileExtension))
            {
                TempData["Error"] = "Only PDF, JPG, JPEG, or PNG files are allowed.";
                return RedirectToAction("Suspended");
            }

            // Save file to wwwroot/uploads
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = Guid.NewGuid().ToString() + fileExtension;
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await proofFile.CopyToAsync(stream);
            }

            // Create proof document record
            var proof = new Proof_Document
            {
                customer_ID = customerId.Value,
                flag_ID = 1,  // Default flag ID (adjust as needed)
                admin_ID = 1,  // Default admin
                file_name = proofFile.FileName,
                file_path = "/uploads/" + uniqueFileName,
                status = "submitted",
                uploaded_at = DateTime.Now
            };

            _context.Proof_Document.Add(proof);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Proof uploaded successfully. The admin will review it.";
            return RedirectToAction("Suspended");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetExchangeRate(string from, string to, decimal amount)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || amount <= 0)
                return Json(new { success = false, message = "Invalid input" });

            if (from == to)
                return Json(new { success = true, result = amount, rate = 1.0 });

            var rate = await _context.Exchange_Rate
                .FirstOrDefaultAsync(r => r.from_currency == from && r.to_currency == to);

            if (rate == null)
                return Json(new { success = false, message = "Exchange rate not available for " + from + " to " + to });

            decimal result = amount * rate.rate;

            return Json(new
            {
                success = true,
                result = Math.Round(result, 2),
                rate = rate.rate
            });
        }
    }
}