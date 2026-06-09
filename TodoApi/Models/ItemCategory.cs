using System.ComponentModel.DataAnnotations;

namespace TodoApi.Models;

public class ItemCategory
{
    public long Id { get; set; }

    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(7)]
    public string Color { get; set; } = "#2563eb";

    [Required]
    public string UserId { get; set; } = string.Empty;

    public List<TodoItem> TodoItems { get; set; } = [];
}
