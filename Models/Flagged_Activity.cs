using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Currency_Transfer_Application.Models
{
    public class Flagged_Activity
    {
        [Key]
        public int flag_id { get; set; }

        public int admin_ID { get; set; }

        public int customer_id { get; set; }

        public string reason { get; set; }

        public string status { get; set; } = "pending";  // 'pending', 'reviewed', 'cleared'

        public DateTime created_at { get; set; } = DateTime.Now;

        [ForeignKey("customer_id")]
        public virtual Customer? Customer { get; set; }
    }
}