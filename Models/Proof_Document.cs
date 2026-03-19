using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Currency_Transfer_Application.Models
{
    public class Proof_Document
    {
        [Key]
        public int document_ID { get; set; }

        public int customer_ID { get; set; }

        public int flag_ID { get; set; }

        public int admin_ID { get; set; }

        public string file_name { get; set; }

        public string file_path { get; set; }

        public string status { get; set; } = "submitted";  // 'submitted', 'approved', 'rejected'

        public DateTime uploaded_at { get; set; } = DateTime.Now;

        [ForeignKey("customer_ID")]
        public virtual Customer? Customer { get; set; }

        [ForeignKey("flag_ID")]
        public virtual Flagged_Activity? FlaggedActivity { get; set; }
    }
}