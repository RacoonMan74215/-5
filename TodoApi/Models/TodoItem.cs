using System.ComponentModel.DataAnnotations;

namespace TodoApi.Models;

public class TodoItem
{
    public long Id { get; set; }

    [Required]
    [MaxLength(160)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(600)]
    public string? Notes { get; set; }

    public bool IsComplete { get; set; }

    public TodoPriority Priority { get; set; } = TodoPriority.Normal;

    public DateOnly? DueDate { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAtUtc { get; set; }

    public long? CategoryId { get; set; }

    public ItemCategory? Category { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
}
