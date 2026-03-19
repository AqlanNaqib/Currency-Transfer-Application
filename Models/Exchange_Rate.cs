using System.ComponentModel.DataAnnotations;

namespace Currency_Transfer_Application.Models
{
    public class Exchange_Rate
    {
        [Key]
        public int rate_id { get; set; }

        public string from_currency { get; set; }

        public string to_currency { get; set; }

        public decimal rate { get; set; }
    }
}