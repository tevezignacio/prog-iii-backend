namespace prog_iii_backend.Dtos
{
    public class userDto
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
    }

    public class LoginDto
    {
        public string Email { get; set; } 
        public string Password { get; set; }
    }

    public class AuthResponseDto
    {
        public string Token { get; set; } 
        public string Username { get; set; }
        public int UserId { get; set; }
    }
}
