using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prog_iii_backend.Dtos;
using prog_iii_backend.Models;


namespace prog_iii_backend.Controllers
{
    [ApiController]
    [Route("users")]

    public class UserController : ControllerBase
    {
        private readonly AppDbContext _db;
        

        public UserController(AppDbContext db, IConfiguration config)
        {
            _db = db;

        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] userDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Todos los campos son obligatorios.");

            if (await _db.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Ya existe un usuario con ese email.");

            if (await _db.Users.AnyAsync(u => u.Username == dto.Username))
                return BadRequest("El nombre de usuario ya está en uso.");

            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = dto.Password,
                CreatedAt = DateTime.UtcNow
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return Ok(new { message = "Usuario registrado correctamente.", userId = user.Id });
        }
    }
}
