using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TodoApi.Dtos;
using TodoApi.Models;

namespace TodoApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories()
    {
        string userId = CurrentUserId();

        var categories = await _context.ItemCategories
            .Where(category => category.UserId == userId)
            .OrderBy(category => category.Name)
            .Select(category => new CategoryDto(
                category.Id,
                category.Name,
                category.Color,
                category.TodoItems.Count(item => !item.IsComplete),
                category.TodoItems.Count(item => item.IsComplete)))
            .ToListAsync();

        return categories;
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<CategoryDto>> GetCategory(long id)
    {
        string userId = CurrentUserId();
        var category = await _context.ItemCategories
            .Where(category => category.UserId == userId && category.Id == id)
            .Select(category => new CategoryDto(
                category.Id,
                category.Name,
                category.Color,
                category.TodoItems.Count(item => !item.IsComplete),
                category.TodoItems.Count(item => item.IsComplete)))
            .SingleOrDefaultAsync();

        return category is null ? NotFound() : category;
    }

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> CreateCategory(CreateCategoryDto dto)
    {
        string userId = CurrentUserId();
        string name = dto.Name.Trim();
        string color = NormalizeColor(dto.Color);

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Название категории обязательно.");
        }

        bool exists = await _context.ItemCategories
            .AnyAsync(category => category.UserId == userId && category.Name == name);

        if (exists)
        {
            return Conflict("Категория с таким названием уже существует.");
        }

        var category = new ItemCategory
        {
            Name = name,
            Color = color,
            UserId = userId
        };

        _context.ItemCategories.Add(category);
        await _context.SaveChangesAsync();

        var result = new CategoryDto(category.Id, category.Name, category.Color, 0, 0);
        return CreatedAtAction(nameof(GetCategory), new { id = category.Id }, result);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> UpdateCategory(long id, UpdateCategoryDto dto)
    {
        if (id != dto.Id)
        {
            return BadRequest("Идентификатор в адресе и теле запроса должен совпадать.");
        }

        string userId = CurrentUserId();
        var category = await _context.ItemCategories
            .SingleOrDefaultAsync(category => category.UserId == userId && category.Id == id);

        if (category is null)
        {
            return NotFound();
        }

        string name = dto.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Название категории обязательно.");
        }

        bool exists = await _context.ItemCategories
            .AnyAsync(other => other.UserId == userId && other.Id != id && other.Name == name);

        if (exists)
        {
            return Conflict("Категория с таким названием уже существует.");
        }

        category.Name = name;
        category.Color = NormalizeColor(dto.Color);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteCategory(long id)
    {
        string userId = CurrentUserId();
        var category = await _context.ItemCategories
            .SingleOrDefaultAsync(category => category.UserId == userId && category.Id == id);

        if (category is null)
        {
            return NotFound();
        }

        _context.ItemCategories.Remove(category);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private string CurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User id claim is missing.");
    }

    private static string NormalizeColor(string? color)
    {
        if (string.IsNullOrWhiteSpace(color))
        {
            return "#2563eb";
        }

        string value = color.Trim();
        return value.Length == 7 && value.StartsWith('#') ? value : "#2563eb";
    }
}
