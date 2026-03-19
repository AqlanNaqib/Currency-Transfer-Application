using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Currency_Transfer_Application.Data;
using Currency_Transfer_Application.Models;

namespace Currency_Transfer_Application.Controllers
{
    public class TransactionController : Controller
    {
        private readonly ApplicationDbContext _context;

        private const decimal MaxAmountPerTransaction = 10000;
        private const decimal MaxAmountPerDay = 50000;
        private const int MaxTransactionsPerDay = 10;
        private const decimal MaxAmountPerMonth = 200000;
        private const int MaxTransactionsPerMonth = 50;

        public TransactionController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int? GetLoggedInCustomerId()
        {
            return HttpContext.Session.GetInt32("CustomerId");
        }

        private async Task<bool> IsCustomerSuspended(int customerId)
        {
            var customer = await _context.Customer.FindAsync(customerId);
            return customer?.status == "suspended";
        }

        private async Task LoadAllAccounts(int customerId)
        {
            ViewBag.Accounts = await _context.CurrencyAccount
                .Where(a => a.customer_ID == customerId)
                .ToListAsync();
        }

        private async Task LoadGbpAccounts(int customerId)
        {
            ViewBag.Accounts = await _context.CurrencyAccount
                .Where(a => a.customer_ID == customerId && a.currency_code == "GBP")
                .ToListAsync();
        }

        private async Task LoadExchangeData(int customerId)
        {
            ViewBag.Accounts = await _context.CurrencyAccount
                .Where(a => a.customer_ID == customerId)
                .ToListAsync();
            ViewBag.ExchangeRates = await _context.Exchange_Rate.ToListAsync();
        }

        private async Task<string?> DetectSuspiciousActivity(int customerId, decimal amount)
        {
            string reason = "";

            if (amount > MaxAmountPerTransaction)
                reason += "Amount exceeds max per transaction. ";

            var today = DateTime.Today;
            var dailyTransactions = await _context.Transaction
                .Where(t => t.customer_ID == customerId && t.created_at.Date == today && t.status == "completed")
                .ToListAsync();
            decimal dailyAmount = dailyTransactions.Sum(t => t.amount);
            int dailyCount = dailyTransactions.Count;

            if (dailyAmount + amount > MaxAmountPerDay || dailyCount + 1 > MaxTransactionsPerDay)
                reason += "Exceeds daily limits. ";

            var thisMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var monthlyTransactions = await _context.Transaction
                .Where(t => t.customer_ID == customerId && t.created_at >= thisMonth && t.status == "completed")
                .ToListAsync();
            decimal monthlyAmount = monthlyTransactions.Sum(t => t.amount);
            int monthlyCount = monthlyTransactions.Count;

            if (monthlyAmount + amount > MaxAmountPerMonth || monthlyCount + 1 > MaxTransactionsPerMonth)
                reason += "Exceeds monthly limits. ";

            return string.IsNullOrEmpty(reason) ? null : reason.Trim();
        }

        public async Task<IActionResult> AddMoney()
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null) return RedirectToAction("Login", "Account");
            if (await IsCustomerSuspended(customerId.Value)) return RedirectToAction("Suspended", "Home");

            await LoadGbpAccounts(customerId.Value);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMoney(int accountId, decimal amount)
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null) return RedirectToAction("Login", "Account");
            if (await IsCustomerSuspended(customerId.Value)) return RedirectToAction("Suspended", "Home");

            if (amount <= 0)
            {
                ViewBag.Error = "Amount must be greater than 0.";
                await LoadGbpAccounts(customerId.Value);
                return View();
            }

            var account = await _context.CurrencyAccount
                .FirstOrDefaultAsync(a =>
                    a.account_ID == accountId &&
                    a.customer_ID == customerId &&
                    a.currency_code == "GBP");

            if (account == null)
            {
                ViewBag.Error = "Funds can only be added to a GBP account.";
                await LoadGbpAccounts(customerId.Value);
                return View();
            }

            account.balance += amount;

            var transaction = new Transaction
            {
                customer_ID = customerId.Value,
                account_ID = accountId,
                transaction_type = "bank_deposit",
                amount = amount,
                status = "completed",
                created_at = DateTime.Now
            };

            _context.Transaction.Add(transaction);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Funds successfully transferred from UK bank account.";
            return RedirectToAction("Dashboard", "Home");
        }

        public async Task<IActionResult> SendMoney()
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null) return RedirectToAction("Login", "Account");
            if (await IsCustomerSuspended(customerId.Value)) return RedirectToAction("Suspended", "Home");

            await LoadAllAccounts(customerId.Value);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMoney(
            int accountId,
            string destinationBank,
            string destinationCountry,
            string destinationCurrency,
            decimal amount)
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null) return RedirectToAction("Login", "Account");
            if (await IsCustomerSuspended(customerId.Value)) return RedirectToAction("Suspended", "Home");

            if (amount <= 0)
            {
                ViewBag.Error = "Amount must be greater than 0.";
                await LoadAllAccounts(customerId.Value);
                return View();
            }

            var account = await _context.CurrencyAccount
                .FirstOrDefaultAsync(a =>
                    a.account_ID == accountId &&
                    a.customer_ID == customerId);

            if (account == null)
            {
                ViewBag.Error = "Invalid source account.";
                await LoadAllAccounts(customerId.Value);
                return View();
            }

            if (account.currency_code != destinationCurrency)
            {
                ViewBag.Error =
                    $"Currency mismatch. Your source account is {account.currency_code} " +
                    $"but destination requires {destinationCurrency}. " +
                    "Please exchange currency first.";
                await LoadAllAccounts(customerId.Value);
                return View();
            }

            if (account.balance < amount)
            {
                ViewBag.Error = "Insufficient balance.";
                await LoadAllAccounts(customerId.Value);
                return View();
            }

            var reason = await DetectSuspiciousActivity(customerId.Value, amount);
            if (reason != null)
            {
                using (var dbTransaction = await _context.Database.BeginTransactionAsync())
                {
                    try
                    {
                        var Transaction = new Transaction
                        {
                            customer_ID = customerId.Value,
                            account_ID = accountId,
                            transaction_type = "international_transfer",
                            amount = amount,
                            status = "pending",
                            created_at = DateTime.Now
                        };
                        _context.Transaction.Add(Transaction);
                        await _context.SaveChangesAsync();

                        var flag = new Flagged_Activity
                        {
                            admin_ID = 1,
                            customer_id = customerId.Value,
                            reason = reason,
                            status = "pending"
                        };
                        _context.Flagged_Activity.Add(flag);
                        await _context.SaveChangesAsync();

                        var customer = await _context.Customer.FindAsync(customerId.Value);
                        customer.status = "suspended";
                        await _context.SaveChangesAsync();

                        await dbTransaction.CommitAsync();
                        TempData["Error"] = "Transaction flagged for review. Account suspended.";
                        return RedirectToAction("Suspended", "Home");
                    }
                    catch
                    {
                        await dbTransaction.RollbackAsync();
                        throw;
                    }
                }
            }

            account.balance -= amount;

            var transaction = new Transaction
            {
                customer_ID = customerId.Value,
                account_ID = accountId,
                transaction_type = "international_transfer",
                amount = amount,
                status = "completed",
                created_at = DateTime.Now
            };

            _context.Transaction.Add(transaction);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Successfully sent {amount:N2} {account.currency_code} to {destinationBank} ({destinationCountry}).";

            return RedirectToAction("Dashboard", "Home");
        }

        public async Task<IActionResult> Exchange()
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null) return RedirectToAction("Login", "Account");
            if (await IsCustomerSuspended(customerId.Value)) return RedirectToAction("Suspended", "Home");

            await LoadExchangeData(customerId.Value);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Exchange(
            int fromAccountId,
            int toAccountId,
            decimal amount)
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null) return RedirectToAction("Login", "Account");
            if (await IsCustomerSuspended(customerId.Value)) return RedirectToAction("Suspended", "Home");

            if (fromAccountId == toAccountId)
            {
                ViewBag.Error = "Source and destination accounts must be different.";
                await LoadExchangeData(customerId.Value);
                return View();
            }

            if (amount <= 0)
            {
                ViewBag.Error = "Amount must be greater than 0.";
                await LoadExchangeData(customerId.Value);
                return View();
            }

            var fromAccount = await _context.CurrencyAccount.FindAsync(fromAccountId);
            var toAccount = await _context.CurrencyAccount.FindAsync(toAccountId);

            if (fromAccount == null || toAccount == null ||
                fromAccount.customer_ID != customerId ||
                toAccount.customer_ID != customerId)
            {
                ViewBag.Error = "Invalid accounts selected.";
                await LoadExchangeData(customerId.Value);
                return View();
            }

            if (fromAccount.balance < amount)
            {
                ViewBag.Error = "Insufficient balance.";
                await LoadExchangeData(customerId.Value);
                return View();
            }

            var rate = await _context.Exchange_Rate
                .FirstOrDefaultAsync(r =>
                    r.from_currency == fromAccount.currency_code &&
                    r.to_currency == toAccount.currency_code);

            if (rate == null)
            {
                ViewBag.Error = "Exchange rate not available.";
                await LoadExchangeData(customerId.Value);
                return View();
            }

            var reason = await DetectSuspiciousActivity(customerId.Value, amount);
            if (reason != null)
            {
                using (var dbTransaction = await _context.Database.BeginTransactionAsync())
                {
                    try
                    {
                        var Transaction = new Transaction
                        {
                            customer_ID = customerId.Value,
                            account_ID = fromAccountId,
                            transaction_type = "currency_exchange",
                            amount = amount,
                            status = "pending",
                            created_at = DateTime.Now
                        };
                        _context.Transaction.Add(Transaction);
                        await _context.SaveChangesAsync();

                        var flag = new Flagged_Activity
                        {
                            admin_ID = 1,
                            customer_id = customerId.Value,
                            reason = reason,
                            status = "pending"
                        };
                        _context.Flagged_Activity.Add(flag);
                        await _context.SaveChangesAsync();

                        var customer = await _context.Customer.FindAsync(customerId.Value);
                        customer.status = "suspended";
                        await _context.SaveChangesAsync();

                        await dbTransaction.CommitAsync();
                        TempData["Error"] = "Transaction flagged for review. Account suspended.";
                        return RedirectToAction("Suspended", "Home");
                    }
                    catch
                    {
                        await dbTransaction.RollbackAsync();
                        throw;
                    }
                }
            }

            decimal convertedAmount = amount * rate.rate;

            fromAccount.balance -= amount;
            toAccount.balance += convertedAmount;

            var transaction = new Transaction
            {
                customer_ID = customerId.Value,
                account_ID = fromAccountId,
                transaction_type = "currency_exchange",
                amount = amount,
                status = "completed",
                created_at = DateTime.Now
            };

            _context.Transaction.Add(transaction);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Exchanged {amount:N2} {fromAccount.currency_code} to {convertedAmount:N2} {toAccount.currency_code}.";

            return RedirectToAction("Dashboard", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestRefund(int transactionId)
        {
            var customerId = GetLoggedInCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            if (!(await IsCustomerSuspended(customerId.Value)))
                return BadRequest("Not suspended.");

            var transaction = await _context.Transaction.FindAsync(transactionId);
            if (transaction == null ||
                transaction.customer_ID != customerId ||
                transaction.status != "pending")
            {
                TempData["Error"] = "Invalid transaction.";
                return RedirectToAction("Suspended", "Home");
            }

            transaction.status = "refund_pending";
            await _context.SaveChangesAsync();

            TempData["Success"] = "Refund request submitted.";
            return RedirectToAction("Suspended", "Home");
        }
    }
}