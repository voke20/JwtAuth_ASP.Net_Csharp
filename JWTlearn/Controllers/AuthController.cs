using JWTlearn.Data;
using System.Text;
using JWTlearn.Entities;
using JWTlearn.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;


namespace JWTlearn.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _config;

        public AuthController(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        // ── REGISTER ──────────────────────────────────────────────
        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
        {
            var emailExists = await _context.Users
                .AnyAsync(u => u.Email == dto.Email);
            // ✅ variable name matches the check below

            if (emailExists)
                return BadRequest("Email already exists");

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new User
            {
                Email = dto.Email,
                PasswordHash = passwordHash,
                Role = "Customer"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var token = GenerateToken(user);

            return Ok(new AuthResponseDto
            {
                Token = token,
                Email = user.Email,
                Role = user.Role
            });
        }

        // ── LOGIN ─────────────────────────────────────────────────
        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == dto.Email);
            // FirstOrDefaultAsync = find the first user where email matches

            if (user is null)
                return Unauthorized("Invalid email or password");
            // 401 Unauthorized

            var passwordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
            // BCrypt.Verify hashes the plain password and compares

            if (!passwordValid)
                return Unauthorized("Invalid email or password");
            // 401 — same vague message as above

            var token = GenerateToken(user);

            return Ok(new AuthResponseDto
            {
                Token = token,
                Email = user.Email,
                Role = user.Role
            });
        }

        // ── PROFILE ───────────────────────────────────────────────
        [HttpGet("profile")]
        [Authorize]
        // [Authorize] locks this endpoint
        // client MUST send a valid JWT token to access it
        // if token is valid, the code runs
        public ActionResult GetProfile()
        // here we are just reading from the token to get the claims
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            // User is a built in property on ControllerBase
            // FindFirst() finds the first claim of that type
            // ?.Value safely gets the value or null if not found

            return Ok(new { userId, email, role });
            // sends back as JSON
        }

        // ── GENERATE TOKEN ────────────────────────────────────────
        private string GenerateToken(User user)
        // private means only used inside this controller and it returns a string(token)
        {
            // ── Step 1: Read settings from appsettings.json
            var secretKey = _config["JwtSettings:SecretKey"]!;
            var issuer = _config["JwtSettings:Issuer"]!;
            var audience = _config["JwtSettings:Audience"]!;
            var expiry = int.Parse(_config["JwtSettings:ExpiryMinutes"]!);
            // the ! at the end tells C# "this will not be null, trust me"
            // _config["JwtSettings:....."] reads from appsettings.json

            // ── Step 2: Create the signing key
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));

            // converts your secret string into a cryptographic key
            // Encoding.UTF8.GetBytes converts "MySecretKey..." to bytes
            // SymmetricSecurityKey wraps those bytes as a usable key
            var creds = new SigningCredentials(
                            key, SecurityAlgorithms.HmacSha256);
            // this is what creates the signature part of the token
            // anyone who changes the token payload will have an invalid signature

            // ── Step 3: Define claims
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                // stores the userId inside the token
                new Claim(ClaimTypes.Email, user.Email),
                // stores email inside the token
                new Claim(ClaimTypes.Role, user.Role)
                 // stores role inside the token
            };

            // ── Step 4: Build the token 
            var token = new JwtSecurityToken(
                issuer: issuer,
                //who created the token
                audience: audience,
                //who the token is for
                claims: claims,
                //data stored in the token
                expires: DateTime.UtcNow.AddMinutes(expiry),
                //time before token expires
                signingCredentials: creds
                //key and algorithm used the token
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
            // WriteToken converts the token object into familiar string format:
        }
    }
}