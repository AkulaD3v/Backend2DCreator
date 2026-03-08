using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using EnvCreatorApi.Models;
using Microsoft.AspNetCore.Identity;
using EnvCreatorApi.Data;
using EnvCreatorApi.DTOs;

namespace EnvCreatorApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EnvironmentController : ControllerBase
{
    private readonly EnvCreatorContext _context;
    private readonly UserManager<User> _userManager;

    public EnvironmentController(EnvCreatorContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateEnvironment([FromBody] EnvironmentDto model)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { Message = "Gebruiker niet geauthenticeerd." });
        }

        if (string.IsNullOrWhiteSpace(model.Name))
        {
            return BadRequest(new { Message = "Naam is verplicht." });
        }

        if (model.Name.Length > 25)
        {
            return BadRequest(new { Message = "De naam mag maximaal 25 karakters bevatten." });
        }

        var existingWorldsCount = await _context.Environments
            .Where(e => e.UserId == currentUserId)
            .CountAsync();

        if (existingWorldsCount >= 5)
        {
            return BadRequest(new { Message = "Je hebt het maximale aantal van 5 2D-werelden bereikt." });
        }

        var duplicateNameExists = await _context.Environments
            .AnyAsync(e => e.UserId == currentUserId && e.Name == model.Name);

        if (duplicateNameExists)
        {
            return BadRequest(new { Message = "Je hebt al een 2D-wereld met deze naam." });
        }

        var newEnvironment = new Environment2D
        {
            Name = model.Name,
            MaxHeight = model.MaxHeight,
            MaxWidth = model.MaxWidth,
            UserId = currentUserId,
            Objects = new List<Object2D>()
        };

        _context.Environments.Add(newEnvironment);
        await _context.SaveChangesAsync();

        return Ok(new { 
            Message = "2D-wereld succesvol aangemaakt.", 
            EnvironmentId = newEnvironment.Id,
            EnvironmentName = newEnvironment.Name 
        });
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetUserEnvironments()
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { Message = "Gebruiker niet geauthenticeerd." });
        }

        var environments = await _context.Environments
            .Where(e => e.UserId == currentUserId)
            .Select(e => new 
            {
                name = e.Name,
                id = e.Id,
                maxHeight = e.MaxHeight,
                maxWidth = e.MaxWidth,
                objectCount = e.Objects != null ? e.Objects.Count : 0
            })
            .ToListAsync();

        return Ok(environments);
    }

    [HttpGet("{environmentName}")]
    public async Task<IActionResult> GetEnvironmentDetails(string environmentName)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { Message = "Gebruiker niet geauthenticeerd." });
        }

        var environment = await _context.Environments
            .Include(e => e.Objects)
            .FirstOrDefaultAsync(e => e.Name == environmentName && e.UserId == currentUserId);

        if (environment == null)
        {
            return NotFound(new { Message = "De opgegeven 2D-wereld is niet gevonden." });
        }

        var objects = environment.Objects.Select(obj => new 
        {
            obj.Id,
            obj.PrefabId,
            obj.PositionX,
            obj.PositionY,
            obj.ScaleX,
            obj.ScaleY,
            obj.RotationZ,
            obj.SortingLayer,
            obj.EnvironmentId
        }).ToList();

        return Ok(new 
        {
            environment.Id,
            environment.Name,
            environment.MaxHeight,
            environment.MaxWidth,
            Objects = objects
        });
    }

    [HttpPost("object")]
    public async Task<IActionResult> AddEnvironmentObject([FromBody] ObjectDto dto)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { Message = "Gebruiker niet geauthenticeerd." });
        }

        var environment = await _context.Environments
            .FirstOrDefaultAsync(e => e.Id == dto.EnvironmentId && e.UserId == currentUserId);

        if (environment == null)
        {
            return NotFound(new { Message = "De opgegeven wereld is niet gevonden of behoort niet tot jou." });
        }

        var newObject = new Object2D
        {
            PrefabId = dto.PrefabId,
            PositionX = dto.PositionX,
            PositionY = dto.PositionY,
            ScaleX = dto.ScaleX,
            ScaleY = dto.ScaleY,
            RotationZ = dto.RotationZ,
            SortingLayer = dto.SortingLayer,
            EnvironmentId = dto.EnvironmentId
        };

        _context.Objects.Add(newObject);
        await _context.SaveChangesAsync();

        return Ok(new { 
            Message = "Object succesvol toegevoegd.", 
            ObjectId = newObject.Id 
        });
    }

    [HttpDelete("{environmentName}")]
    public async Task<IActionResult> RemoveEnvironment(string environmentName)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { Message = "Gebruiker niet geauthenticeerd." });
        }

        var environment = await _context.Environments
            .Include(e => e.Objects)
            .FirstOrDefaultAsync(e => e.Name == environmentName && e.UserId == currentUserId);

        if (environment == null)
        {
            return NotFound(new { Message = "De opgegeven 2D-wereld is niet gevonden." });
        }

        _context.Environments.Remove(environment);
        await _context.SaveChangesAsync();

        return Ok(new { Message = "2D-wereld en bijbehorende objecten succesvol verwijderd." });
    }
}
