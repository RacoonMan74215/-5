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
public class TodoItemsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TodoItemsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TodoItemDto>>> GetTodoItems(
        long? categoryId,
        bool? isComplete,
        TodoPriority? priority,
        string? due,
        string? search)
    {
        IQueryable<TodoItem> query = OwnedItems()
            .Include(item => item.Category);

        if (categoryId.HasValue)
        {
            query = query.Where(item => item.CategoryId == categoryId.Value);
        }

        if (isComplete.HasValue)
        {
            query = query.Where(item => item.IsComplete == isComplete.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(item => item.Priority == priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string value = search.Trim();
            query = query.Where(item =>
                item.Name.Contains(value) ||
                (item.Notes != null && item.Notes.Contains(value)));
        }

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        query = due?.ToLowerInvariant() switch
        {
            "overdue" => query.Where(item => !item.IsComplete && item.DueDate < today),
            "today" => query.Where(item => item.DueDate == today),
            "week" => query.Where(item => item.DueDate >= today && item.DueDate <= today.AddDays(7)),
            "none" => query.Where(item => item.DueDate == null),
            _ => query
        };

        var items = await query
            .OrderBy(item => item.IsComplete)
            .ThenBy(item => item.DueDate == null)
            .ThenBy(item => item.DueDate)
            .ThenByDescending(item => item.Priority)
            .ThenBy(item => item.Name)
            .Select(item => ToDto(item))
            .ToListAsync();

        return items;
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<TodoItemDto>> GetTodoItem(long id)
    {
        var item = await OwnedItems()
            .Include(item => item.Category)
            .SingleOrDefaultAsync(item => item.Id == id);

        return item is null ? NotFound() : ToDto(item);
    }

    [HttpGet("stats")]
    public async Task<ActionResult<TodoStatsDto>> GetStats()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var items = OwnedItems();

        return new TodoStatsDto(
            await items.CountAsync(),
            await items.CountAsync(item => !item.IsComplete),
            await items.CountAsync(item => item.IsComplete),
            await items.CountAsync(item => !item.IsComplete && item.DueDate < today),
            await items.CountAsync(item => item.DueDate == today));
    }

    [HttpPost]
    public async Task<ActionResult<TodoItemDto>> CreateTodoItem(CreateTodoItemDto dto)
    {
        string userId = CurrentUserId();
        string name = dto.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Название дела обязательно.");
        }

        if (!await CategoryBelongsToUser(dto.CategoryId, userId))
        {
            return BadRequest("Категория не найдена.");
        }

        var item = new TodoItem
        {
            Name = name,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
            Priority = dto.Priority,
            DueDate = dto.DueDate,
            CategoryId = dto.CategoryId,
            UserId = userId
        };

        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();
        await _context.Entry(item).Reference(current => current.Category).LoadAsync();

        return CreatedAtAction(nameof(GetTodoItem), new { id = item.Id }, ToDto(item));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> UpdateTodoItem(long id, UpdateTodoItemDto dto)
    {
        if (id != dto.Id)
        {
            return BadRequest("Идентификатор в адресе и теле запроса должен совпадать.");
        }

        string userId = CurrentUserId();
        var item = await OwnedItems().SingleOrDefaultAsync(item => item.Id == id);

        if (item is null)
        {
            return NotFound();
        }

        string name = dto.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Название дела обязательно.");
        }

        if (!await CategoryBelongsToUser(dto.CategoryId, userId))
        {
            return BadRequest("Категория не найдена.");
        }

        item.Name = name;
        item.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        item.Priority = dto.Priority;
        item.DueDate = dto.DueDate;
        item.CategoryId = dto.CategoryId;
        SetCompletion(item, dto.IsComplete);

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id:long}/complete")]
    public async Task<IActionResult> ToggleTodoItem(long id, ToggleTodoItemDto dto)
    {
        var item = await OwnedItems().SingleOrDefaultAsync(item => item.Id == id);
        if (item is null)
        {
            return NotFound();
        }

        SetCompletion(item, dto.IsComplete);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteTodoItem(long id)
    {
        var item = await OwnedItems().SingleOrDefaultAsync(item => item.Id == id);
        if (item is null)
        {
            return NotFound();
        }

        _context.TodoItems.Remove(item);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private IQueryable<TodoItem> OwnedItems()
    {
        string userId = CurrentUserId();
        return _context.TodoItems.Where(item => item.UserId == userId);
    }

    private async Task<bool> CategoryBelongsToUser(long? categoryId, string userId)
    {
        return categoryId is null ||
            await _context.ItemCategories.AnyAsync(category => category.Id == categoryId && category.UserId == userId);
    }

    private string CurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User id claim is missing.");
    }

    private static void SetCompletion(TodoItem item, bool isComplete)
    {
        if (item.IsComplete == isComplete)
        {
            return;
        }

        item.IsComplete = isComplete;
        item.CompletedAtUtc = isComplete ? DateTime.UtcNow : null;
    }

    private static TodoItemDto ToDto(TodoItem item)
    {
        return new TodoItemDto(
            item.Id,
            item.Name,
            item.Notes,
            item.IsComplete,
            item.Priority,
            item.DueDate,
            item.CreatedAtUtc,
            item.CompletedAtUtc,
            item.CategoryId,
            item.Category?.Name,
            item.Category?.Color);
    }
}
