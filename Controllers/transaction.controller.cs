using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prog_iii_backend.Dtos;
using prog_iii_backend.Models;
using System.Text.Json;


namespace prog_iii_backend.Controllers;

[ApiController]
[Route("transactions")]
public class TransactionController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;

    private static readonly string[] ValidCryptos = { "btc", "eth", "usdc" };
    private const string Exchange = "satoshitango";

    public TransactionController(AppDbContext db, IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
    }

    
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int userId)
    {
        if (userId <= 0) return BadRequest("userId requerido.");

        var transactions = await _db.Transactions
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return Ok(transactions);
    }


    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, [FromQuery] int userId)
    {
        if (userId <= 0)
            return BadRequest("userId requerido.");

        var transaction = await _db.Transactions
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

        if (transaction == null)
            return NotFound();

        return Ok(transaction);
    }


    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTransactionDto dto)
    {
        if (dto.UserId <= 0)
            return BadRequest("userId requerido.");

        if (dto.CryptoAmount <= 0)
            return BadRequest("La cantidad debe ser mayor a 0.");

        dto.CryptoCode = dto.CryptoCode.ToLower();

        if (!ValidCryptos.Contains(dto.CryptoCode))
            return BadRequest($"Criptomoneda no soportada. Las válidas son: {string.Join(", ", ValidCryptos)}");

        if (dto.Action != "purchase" && dto.Action != "sale")
            return BadRequest("La acción debe ser 'purchase' o 'sale'.");

        if (dto.Action == "sale")
        {
            var disponible = await ObtenerCantidadDisponible(dto.UserId, dto.CryptoCode);

            if (dto.CryptoAmount > disponible)
                return BadRequest($"No tenés suficiente {dto.CryptoCode.ToUpper()}. Disponible: {disponible}");
        }

        decimal price;

        try
        {
            price = await ObtenerPrecio(dto.CryptoCode, dto.Action);
        }
        catch
        {
            return StatusCode(502, "No se pudo obtener el precio de la criptomoneda.");
        }

        var transaction = new Transaction
        {
            UserId = dto.UserId,
            CryptoCode = dto.CryptoCode,
            Action = dto.Action,
            CryptoAmount = dto.CryptoAmount,
            Money = Math.Round(dto.CryptoAmount * price, 2),
            Datetime = DateTime.SpecifyKind(dto.Datetime, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow
        };

        _db.Transactions.Add(transaction);

        await _db.SaveChangesAsync();

        return Ok(transaction);
    }

    [HttpPatch("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTransactionDto dto)
    {
        if (dto.UserId <= 0) return BadRequest("userId requerido.");

        var transaction = await _db.Transactions
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == dto.UserId);

        if (transaction == null) return NotFound();

        if (dto.CryptoCode != null) transaction.CryptoCode = dto.CryptoCode.ToLower();
        if (dto.Action != null) transaction.Action = dto.Action;
        if (dto.CryptoAmount.HasValue) transaction.CryptoAmount = dto.CryptoAmount.Value;
        if (dto.Money.HasValue) transaction.Money = dto.Money.Value;
        if (dto.Datetime.HasValue) transaction.Datetime = dto.Datetime.Value;

        await _db.SaveChangesAsync();
        return Ok(transaction);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] int userId)
    {
        if (userId <= 0) return BadRequest("userId requerido.");

        var transaction = await _db.Transactions
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

        if (transaction == null) return NotFound();

        _db.Transactions.Remove(transaction);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("portfolio")]
    public async Task<IActionResult> GetPortfolio([FromQuery] int userId)
    {
        if (userId <= 0) return BadRequest("userId requerido.");

        var result = new List<object>();
        decimal total = 0;

        foreach (var crypto in ValidCryptos)
        {
            var purchased = await _db.Transactions
                .Where(t => t.UserId == userId && t.CryptoCode == crypto && t.Action == "purchase")
                .SumAsync(t => (decimal?)t.CryptoAmount) ?? 0;

            var sold = await _db.Transactions
                .Where(t => t.UserId == userId && t.CryptoCode == crypto && t.Action == "sale")
                .SumAsync(t => (decimal?)t.CryptoAmount) ?? 0;

            var amount = purchased - sold;
            if (amount <= 0) continue;

            decimal price = 0;
            try
            {
                var client = _httpClientFactory.CreateClient();
                var response = await client.GetStringAsync(
                    $"https://criptoya.com/api/{Exchange}/{crypto}/ars/1");
                using var json = System.Text.Json.JsonDocument.Parse(response);
                price = json.RootElement.GetProperty("totalBid").GetDecimal();
            }
            catch { }

            var value = Math.Round(amount * price, 2);
            total += value;

            result.Add(new
            {
                crypto_code = crypto,
                amount,
                current_price = price,
                value_ars = value
            });
        }

        return Ok(new { holdings = result, total_ars = Math.Round(total, 2) });
    }

    private async Task<decimal> ObtenerCantidadDisponible(int userId, string cryptoCode)
    {
        var purchased = await _db.Transactions
            .Where(t =>
                t.UserId == userId &&
                t.CryptoCode == cryptoCode &&
                t.Action == "purchase")
            .SumAsync(t => (decimal?)t.CryptoAmount) ?? 0;

        var sold = await _db.Transactions
            .Where(t =>
                t.UserId == userId &&
                t.CryptoCode == cryptoCode &&
                t.Action == "sale")
            .SumAsync(t => (decimal?)t.CryptoAmount) ?? 0;

        return purchased - sold;
    }

    private async Task<decimal> ObtenerPrecio(string cryptoCode, string action)
    {
        var client = _httpClientFactory.CreateClient();

        var response = await client.GetStringAsync(
            $"https://criptoya.com/api/{Exchange}/{cryptoCode}/ars/1");

        using var json = JsonDocument.Parse(response);

        var campo = action == "purchase"
            ? "totalAsk"
            : "totalBid";

        return json.RootElement
            .GetProperty(campo)
            .GetDecimal();
    }
}
