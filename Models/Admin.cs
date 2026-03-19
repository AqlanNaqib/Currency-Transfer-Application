using System.ComponentModel.DataAnnotations;

namespace Currency_Transfer_Application.Models
{
    public class Admin
    {
        [Key]
        public int Admin_ID { get; set; }
        public string username { get; set; }
        public string password_hash { get; set; }
        public string created_at { get; set; }
    }
}
