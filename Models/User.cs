using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace prog_iii_backend.Models
{
    public class User
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("username")]
        [Required]
        public string Username { get; set; } = "";

        [Column("email")]
        [Required]
        public string Email { get; set; } = "";

        [Column("password_hash")]
        [Required]
        public string PasswordHash { get; set; } = "";

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<Transaction> Transactions { get; set; } = new();
    }
}
