namespace JWTlearn.Models
{
    public class RegisterDto
    {
        public required string Email { get; set; } = string.Empty;
        public required string Password { get; set; } = string.Empty;
    }
}
