using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Currency_Transfer_Application.Models
{
    public class CurrencyAccount
    {
        [Key]
        public int account_ID { get; set; }

        public int customer_ID { get; set; }

        public string currency_code { get; set; }

        public decimal balance { get; set; } = 0;

        public DateTime created_at { get; set; } = DateTime.Now;

        // Navigation property
        [ForeignKey("customer_ID")]
        public virtual Customer? Customer { get; set; }
    }
}