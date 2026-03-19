using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Currency_Transfer_Application.Data;

namespace Currency_Transfer_Application.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password)
        {
            var admin = await _context.Admin
                .FirstOrDefaultAsync(a =>
                    a.username == username &&
                    a.password_hash == password); // Note: should hash password

            if (admin != null)
            {
                HttpContext.Session.SetString("IsAdmin", "true");
                HttpContext.Session.SetString("AdminUsername", admin.username);
                return RedirectToAction("Dashboard");
            }

            ViewBag.Error = "Invalid admin credentials";
            return View();
        }

        public async Task<IActionResult> Dashboard()
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true")
                return RedirectToAction("Login");

            ViewBag.AdminName = HttpContext.Session.GetString("AdminUsername");

            // Load flagged activities, proof documents, and refund requests
            ViewBag.FlaggedActivities = await _context.Flagged_Activity
                .OrderByDescending(f => f.created_at)
                .ToListAsync();

            ViewBag.ProofDocuments = await _context.Proof_Document
                .OrderByDescending(p => p.uploaded_at)
                .ToListAsync();

            ViewBag.RefundRequests = await _context.Transaction
                .Where(t => t.status == "refund_pending")
                .Include(t => t.Customer)
                .OrderByDescending(t => t.created_at)
                .ToListAsync();

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> RequestProof(int flagId)
        {
            var flag = await _context.Flagged_Activity.FindAsync(flagId);
            if (flag != null)
            {
                flag.status = "reviewed";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> ClearFlag(int flagId)
        {
            var flag = await _context.Flagged_Activity.FindAsync(flagId);
            if (flag != null)
            {
                flag.status = "cleared";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> SuspendAccount(int customerId)
        {
            var customer = await _context.Customer.FindAsync(customerId);
            if (customer != null)
            {
                customer.status = "suspended";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> ApproveDocument(int documentId)
        {
            var doc = await _context.Proof_Document.FindAsync(documentId);
            if (doc != null)
            {
                doc.status = "approved";
                // Clear the associated flag and unsuspend the customer
                var flag = await _context.Flagged_Activity.FindAsync(doc.flag_ID);
                if (flag != null) flag.status = "cleared";
                var customer = await _context.Customer.FindAsync(doc.customer_ID);
                if (customer != null) customer.status = "active";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> RejectDocument(int documentId)
        {
            var doc = await _context.Proof_Document.FindAsync(documentId);
            if (doc != null)
            {
                doc.status = "rejected";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Dashboard");
        }

        public IActionResult ManageLimits()
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true")
                return RedirectToAction("Login");

            // hardcoded limits for demonstration
            ViewBag.MaxAmountPerTransaction = 10000;
            ViewBag.MaxAmountPerDay = 50000;
            ViewBag.MaxTransactionsPerDay = 10;
            ViewBag.MaxAmountPerMonth = 200000;
            ViewBag.MaxTransactionsPerMonth = 50;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ApproveRefund(int transactionId)
        {
            var transaction = await _context.Transaction.FindAsync(transactionId);
            if (transaction != null && transaction.status == "refund_pending")
            {
                var account = await _context.CurrencyAccount
                    .FirstOrDefaultAsync(a =>
                        a.customer_ID == transaction.customer_ID &&
                        a.account_ID == transaction.account_ID);

                if (account != null)
                {
                    string transType = transaction.transaction_type?.ToLower() ?? "";

                    // Only add money back for transactions that originally deducted funds
                    if (transType == "international_transfer" ||
                        transType == "local_transfer" ||
                        transType == "exchange")
                    {
                        account.balance += transaction.amount;
                    }
                }

                transaction.status = "refund_approved";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> RejectRefund(int transactionId)
        {
            var transaction = await _context.Transaction.FindAsync(transactionId);
            if (transaction != null && transaction.status == "refund_pending")
            {
                transaction.status = "refund_rejected";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Dashboard");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}