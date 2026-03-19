using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Currency_Transfer_Application.Data;
using Currency_Transfer_Application.Models;

namespace Currency_Transfer_Application.Controllers
{
    public class CurrencyAccountsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CurrencyAccountsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int? GetLoggedInCustomerId()
        {
            return HttpContext.Session.GetInt32("CustomerId");
        }

        public IActionResult Create()
        {
            if (GetLoggedInCustomerId() == null)
                return RedirectToAction("Login", "Account");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string currencyCode)
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            var existingAccount = await _context.CurrencyAccount
                .FirstOrDefaultAsync(a =>
                    a.customer_ID == customerId &&
                    a.currency_code == currencyCode);

            if (existingAccount != null)
            {
                ViewBag.Error = $"You already have a {currencyCode} account.";
                return View();
            }

            var account = new CurrencyAccount
            {
                customer_ID = customerId.Value,
                currency_code = currencyCode,
                balance = 0,
                created_at = DateTime.Now
            };

            _context.CurrencyAccount.Add(account);
            await _context.SaveChangesAsync();

            return RedirectToAction("Dashboard", "Home");
        }

        public async Task<IActionResult> Delete(int? id)
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            if (id == null)
                return NotFound();

            var account = await _context.CurrencyAccount
                .FirstOrDefaultAsync(a =>
                    a.account_ID == id &&
                    a.customer_ID == customerId);

            if (account == null)
                return NotFound();

            return View(account);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            var account = await _context.CurrencyAccount
                .FirstOrDefaultAsync(a =>
                    a.account_ID == id &&
                    a.customer_ID == customerId);

            if (account == null)
                return NotFound();

            if (account.balance != 0)
            {
                TempData["Error"] = "Account balance must be zero before deletion.";
                return RedirectToAction("Dashboard", "Home");
            }

            _context.CurrencyAccount.Remove(account);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{account.currency_code} account deleted successfully.";
            return RedirectToAction("Dashboard", "Home");
        }
    }
}