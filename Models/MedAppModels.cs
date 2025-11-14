using System;
using System.ComponentModel.DataAnnotations;

namespace MedApp.Models
{
    public class Medicine
    {
        public int MedicineId { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; }

        [StringLength(200)]
        public string Company { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [DataType(DataType.Date)]
        public DateTime ExpiryDate { get; set; }

        public int Stock { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public string Description { get; set; } = "";
    }

    public class LoginHistory
    {
        public int Id { get; set; }
        public string Provider { get; set; }
        public string ProviderKey { get; set; }
        public string Email { get; set; }
        public string Name { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

}
