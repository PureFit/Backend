namespace Backend.Application.DTOs.Excercises;

public class MuscleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? NameRu { get; set; }
    public string? ImageUrl { get; set; }
    public int RecoveryHoursMin { get; set; } = 48;
    public int RecoveryHoursMax { get; set; } = 72;
}
