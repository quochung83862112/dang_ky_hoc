namespace Registration.API.Models;

public class Student
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string StudentCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
        = DateTimeOffset.UtcNow;

    public ICollection<Registration> Registrations { get; set; }
        = new List<Registration>();
}