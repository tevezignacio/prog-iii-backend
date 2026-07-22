using System;

namespace prog_iii_backend.Dtos
{
    public class CreateTransactionDto
    {
        public int UserId { get; set; }
        public string CryptoCode { get; set; } 
        public string Action { get; set; } 
        public decimal CryptoAmount { get; set; }
        public DateTime Datetime { get; set; }
    }

    public class UpdateTransactionDto
    {
        public int UserId { get; set; }
        public string? CryptoCode { get; set; }
        public string? Action { get; set; }
        public decimal? CryptoAmount { get; set; }
        public decimal? Money { get; set; }
        public DateTime? Datetime { get; set; }
    }

}
