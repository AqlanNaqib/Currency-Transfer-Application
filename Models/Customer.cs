using System.ComponentModel.DataAnnotations;

namespace Currency_Transfer_Application.Models
{
    public class Customer
    {
        [Key]
        public int Customer_ID { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string? password_hash { get; set; }  
        public string? status { get; set; }          
        public DateTime date_of_birth { get; set; }
        public string? created_at { get; set; }      
    }
}