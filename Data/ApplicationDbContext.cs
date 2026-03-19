using Microsoft.EntityFrameworkCore;
using Currency_Transfer_Application.Models;

namespace Currency_Transfer_Application.Data
{
    public class ApplicationDbContext: DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options): base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
        }

        public DbSet<Customer> Customer { get; set; }
        public DbSet<Transaction> Transaction { get; set; }
        public DbSet<CurrencyAccount> CurrencyAccount { get; set; }
        public DbSet<Flagged_Activity> Flagged_Activity { get; set; }
        public DbSet<Proof_Document> Proof_Document { get; set; }
        public DbSet<Exchange_Rate> Exchange_Rate { get; set; }
        public DbSet<Admin> Admin { get; set; }
    }
}
