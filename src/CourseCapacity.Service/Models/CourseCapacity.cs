
namespace CourseCapacity.Service.Models;

public class CourseCapacity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CourseId { get; set; }

    public int Capacity { get; set; }

    public int RegisteredCount { get; set; }

    public int RemainingSlots => Capacity - RegisteredCount;
}

