namespace Registration.API.Models;

public class Course
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string CourseCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Credits { get; set; }

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Registration> Registrations { get; set; }
        = new List<Registration>();
}