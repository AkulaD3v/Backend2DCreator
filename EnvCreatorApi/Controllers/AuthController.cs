using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using EnvCreatorApi.Models;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EnvCreatorApi.DTOs;

namespace EnvCreatorApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<User> _userManager;
    private readonly IConfiguration _configuration;

    public AuthController(UserManager<User> userManager, IConfiguration configuration)
    {
        _userManager = userManager;
        _configuration = configuration;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto model)
    {
        if (string.IsNullOrWhiteSpace(model.Username) || string.IsNullOrWhiteSpace(model.Password))
        {
            return BadRequest(new { Message = "Gebruikersnaam en wachtwoord zijn verplicht." });
        }

        var existingUser = await _userManager.FindByNameAsync(model.Username);
        if (existingUser != null)
        {
            return BadRequest(new { Message = "Deze gebruikersnaam is al in gebruik." });
        }

        var newUser = new User
        {
            UserName = model.Username,
            Email = $"{model.Username}@example.com",
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(newUser, model.Password);

        if (createResult.Succeeded)
        {
            return Ok(new { Message = "Gebruiker succesvol geregistreerd.", Username = newUser.UserName });
        }

        var errors = createResult.Errors.Select(e => e.Description).ToList();
        return BadRequest(new { Message = "Registratie mislukt.", Errors = errors });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto model)
    {
        if (string.IsNullOrWhiteSpace(model.Username) || string.IsNullOrWhiteSpace(model.Password))
        {
            return BadRequest(new { Message = "Gebruikersnaam en wachtwoord zijn verplicht." });
        }

        var user = await _userManager.FindByNameAsync(model.Username);

        if (user == null)
        {
            return Unauthorized(new { Message = "Ongeldige inloggegevens." });
        }

        var isPasswordValid = await _userManager.CheckPasswordAsync(user, model.Password);

        if (!isPasswordValid)
        {
            return Unauthorized(new { Message = "Ongeldige inloggegevens." });
        }

        var token = CreateAccessToken(user);
        return Ok(new { Token = token, Username = user.UserName });
    }

    private string CreateAccessToken(User user)
    {
        var secretKey = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured");
        var keyBytes = Encoding.UTF8.GetBytes(secretKey);
        
        var symmetricKey = new SymmetricSecurityKey(keyBytes);
        var signingCredentials = new SigningCredentials(
            symmetricKey, 
            SecurityAlgorithms.HmacSha256Signature);

        var userClaims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.UserName ?? ""),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim("uid", user.Id),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName ?? ""),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(userClaims),
            Expires = DateTime.UtcNow.AddMinutes(60),
            SigningCredentials = signingCredentials,
            NotBefore = DateTime.UtcNow
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
