namespace JWTlearn.Entities
{
    public class User
    {
        public int Id { get; set; }
        public required string Email { get; set; } = string.Empty;
        public required string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = "Customer";

    }
}
