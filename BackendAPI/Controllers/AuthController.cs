using Microsoft.AspNetCore.Mvc;
using BackendAPI.Models;
using BackendAPI.Data;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BackendAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        // Memasukkan AppDbContext dan IConfiguration
        public AuthController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public IActionResult Register([FromBody] UserDto request)
        {
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
                return BadRequest(new { message = "Username dan Password tidak boleh kosong!" });

            var existingUser = _context.Users.FirstOrDefault(u => u.Username == request.Username);
            if (existingUser != null)
                return BadRequest(new { message = "Username sudah terdaftar! Silakan gunakan yang lain." });

            var newUser = new UserDto { Username = request.Username, Password = request.Password };
            _context.Users.Add(newUser);
            _context.SaveChanges();

            return Ok(new { message = "Register berhasil untuk user: " + request.Username });
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] UserDto request)
        {
            var validUser = _context.Users.FirstOrDefault(u => u.Username == request.Username && u.Password == request.Password);

            if (validUser != null)
            {
                
                var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
                var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

                var claims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, validUser.Id.ToString()),
                    new Claim(ClaimTypes.Name, validUser.Username)
                };

                var token = new JwtSecurityToken(
                    issuer: _configuration["Jwt:Issuer"],
                    audience: _configuration["Jwt:Audience"],
                    claims: claims,
                    expires: DateTime.Now.AddHours(2), 
                    signingCredentials: credentials);

                var actualToken = new JwtSecurityTokenHandler().WriteToken(token);

                return Ok(new { message = "Login sukses!", token = actualToken });
            }

            return Unauthorized(new { message = "Username atau Password salah!" });
        }
    }
}