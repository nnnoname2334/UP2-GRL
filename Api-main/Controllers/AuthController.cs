using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PR3_API.DTO;
using PR3_API.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PR3_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly PR3_API_DBContext _context;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<User> _hasher;

        public AuthController(
            PR3_API_DBContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
            _hasher = new PasswordHasher<User>();
        }

        // РЕГИСТРАЦИЯ
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            // Проверяем, существует ли такой логин
            var existingUser = await _context.Users
                .AnyAsync(u => u.Login == dto.Login);

            if (existingUser)
            {
                return BadRequest(new
                {
                    message = "Пользователь с таким логином уже существует"
                });
            }

            // Создаем пользователя
            var user = new User
            {
                Login = dto.Login,
                Phone = dto.Phone,
                DeliveryAddress = dto.DeliveryAddress,
                Role = "User"
            };

            // Хешируем пароль
            user.PasswordHash = _hasher.HashPassword(
                user,
                dto.Password
            );

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Регистрация прошла успешно",
                userId = user.Id,
                login = user.Login
            });
        }

        // АВТОРИЗАЦИЯ
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Login == request.Login);

            if (user == null)
            {
                return Unauthorized(new
                {
                    message = "Неверный логин или пароль"
                });
            }

            var result = _hasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    message = "Неверный логин или пароль"
                });
            }

            // Настройки JWT
            var jwtSettings = _configuration.GetSection("Jwt");

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings["Key"]!)
            );

            // Данные, которые будут записаны в токен
            var claims = new[]
            {
                new Claim("sub", user.Id.ToString()),
                new Claim("name", user.Login),
                new Claim("role", user.Role)
            };

            // Создаем JWT
            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256
                )
            );

            var accessToken = new JwtSecurityTokenHandler()
                .WriteToken(token);

            return Ok(new
            {
                access_token = accessToken,
                token_type = "Bearer"
            });
        }

        // Получение информации о текущем пользователе
        [Authorize]
        [HttpGet("me")]
        public IActionResult Me()
        {
            return Ok(new
            {
                id = User.FindFirst("sub")?.Value,
                login = User.Identity?.Name,
                role = User.FindFirst("role")?.Value
            });
        }
    }
}
