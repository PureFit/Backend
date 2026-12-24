namespace Backend.Application.DTOs.Social;

public class FriendActivityDto
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = "";
    public string? AvatarUrl { get; set; }

    public Guid? SetId { get; set; }
    public string? SetName { get; set; }
    public string? SetImageUrl { get; set; }
    public string? BodyPartFocus { get; set; }
    public int ExerciseCount { get; set; }
    public bool IsPublicSet { get; set; }

    public DateTime OccurredAt { get; set; }
}
