namespace TodoApi.Dtos;

public record CategoryDto(long Id, string Name, string Color, int ActiveCount, int CompletedCount);

public record CreateCategoryDto(string Name, string Color);

public record UpdateCategoryDto(long Id, string Name, string Color);
