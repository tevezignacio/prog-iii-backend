using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace prog_iii_backend.Models
{
    public class Transaction
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("crypto_code")]
        [Required]
        public string CryptoCode { get; set; } = "";

        [Column("action")]
        [Required]
        public string Action { get; set; } = "";

        [Column("crypto_amount")]
        public decimal CryptoAmount { get; set; }

        [Column("money")]
        public decimal Money { get; set; }

        [Column("datetime")]
        public DateTime Datetime { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User? User { get; set; } 
    }
}
