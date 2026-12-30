namespace Registration.API.Models;

public class Registration
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }

    public Guid CourseId { get; set; }

    public RegistrationStatus Status { get; set; }
        = RegistrationStatus.Registered;

    public DateTimeOffset RegisteredAt { get; set; }
        = DateTimeOffset.UtcNow;

    public DateTimeOffset? CancelledAt { get; set; }

    public Student Student { get; set; } = null!;

    public Course Course { get; set; } = null!;
}