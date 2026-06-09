using TodoApi.Models;

namespace TodoApi.Dtos;

public record TodoItemDto(
    long Id,
    string Name,
    string? Notes,
    bool IsComplete,
    TodoPriority Priority,
    DateOnly? DueDate,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc,
    long? CategoryId,
    string? CategoryName,
    string? CategoryColor);

public record CreateTodoItemDto(
    string Name,
    string? Notes,
    TodoPriority Priority,
    DateOnly? DueDate,
    long? CategoryId);

public record UpdateTodoItemDto(
    long Id,
    string Name,
    string? Notes,
    bool IsComplete,
    TodoPriority Priority,
    DateOnly? DueDate,
    long? CategoryId);

public record ToggleTodoItemDto(bool IsComplete);

public record TodoStatsDto(int Total, int Active, int Completed, int Overdue, int DueToday);
