namespace CourseCapacity.Service.Services;

public record CapacitySnapshot(
    Guid CourseId,
    int Capacity,
    int RegisteredCount)
{
    public int RemainingSlots => Math.Max(0, Capacity - RegisteredCount);
    public bool HasAvailableSlot => RegisteredCount < Capacity;
}

public enum CapacityMutationError
{
    None = 0,
    CourseNotFound = 1,
    CourseFull = 2,
    NoReservedSlots = 3
}

public record CapacityMutationResult(
    bool Success,
    CapacityMutationError Error,
    string Message,
    CapacitySnapshot? Snapshot);

public interface ICapacityStore
{
    Task<CapacitySnapshot?> GetAsync(Guid courseId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CapacitySnapshot>> GetAllAsync(
        IReadOnlyCollection<Guid>? courseIds = null,
        CancellationToken cancellationToken = default);

    Task<CapacityMutationResult> TryReserveSlotAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<CapacityMutationResult> TryReleaseSlotAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);
}
