using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Currency_Transfer_Application.Models
{
    public class Transaction
    {
        [Key]
        public int transaction_id { get; set; }

        public int customer_ID { get; set; }

        public int account_ID { get; set; }

        public string transaction_type { get; set; }

        public decimal amount { get; set; }

        public string status { get; set; } = "completed";

        public DateTime created_at { get; set; } = DateTime.Now;

        [ForeignKey("customer_ID")]
        public virtual Customer? Customer { get; set; }
    }
}
