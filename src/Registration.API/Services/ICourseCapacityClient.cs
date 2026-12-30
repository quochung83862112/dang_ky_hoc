using CourseCapacity.Contracts.Grpc;

namespace Registration.API.Services;

public record CourseCapacityInfo(
    bool Found,
    Guid CourseId,
    int Capacity,
    int RegisteredCount,
    int RemainingSlots,
    bool HasAvailableSlot);

public record SlotMutationOutcome(
    bool Success,
    string Message,
    bool IsNotFound,
    bool IsCourseFull,
    int Capacity,
    int RegisteredCount,
    int RemainingSlots);

public interface ICourseCapacityClient
{
    Task<CourseCapacityInfo> CheckCapacityAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, CourseCapacityInfo>> GetAllCapacitiesAsync(
        IReadOnlyCollection<Guid>? courseIds = null,
        CancellationToken cancellationToken = default);

    Task<SlotMutationOutcome> ReserveSlotAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<SlotMutationOutcome> ReleaseSlotAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);
}

public class GrpcCourseCapacityClient : ICourseCapacityClient
{
    private readonly CourseCapacityGrpc.CourseCapacityGrpcClient _client;

    public GrpcCourseCapacityClient(CourseCapacityGrpc.CourseCapacityGrpcClient client)
    {
        _client = client;
    }

    public async Task<CourseCapacityInfo> CheckCapacityAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var reply = await _client.CheckCapacityAsync(
            new CourseIdRequest { CourseId = courseId.ToString() },
            cancellationToken: cancellationToken);

        return MapInfo(reply);
    }

    public async Task<IReadOnlyDictionary<Guid, CourseCapacityInfo>> GetAllCapacitiesAsync(
        IReadOnlyCollection<Guid>? courseIds = null,
        CancellationToken cancellationToken = default)
    {
        var request = new GetAllCapacitiesRequest();
        if (courseIds is { Count: > 0 })
        {
            request.CourseIds.AddRange(courseIds.Select(id => id.ToString()));
        }

        var reply = await _client.GetAllCapacitiesAsync(request, cancellationToken: cancellationToken);

        var result = new Dictionary<Guid, CourseCapacityInfo>();
        foreach (var item in reply.Items)
        {
            if (Guid.TryParse(item.CourseId, out var id))
            {
                result[id] = MapInfo(item);
            }
        }

        return result;
    }

    public async Task<SlotMutationOutcome> ReserveSlotAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var reply = await _client.ReserveSlotAsync(
            new CourseIdRequest { CourseId = courseId.ToString() },
            cancellationToken: cancellationToken);

        return MapMutation(reply);
    }

    public async Task<SlotMutationOutcome> ReleaseSlotAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var reply = await _client.ReleaseSlotAsync(
            new CourseIdRequest { CourseId = courseId.ToString() },
            cancellationToken: cancellationToken);

        return MapMutation(reply);
    }

    private static CourseCapacityInfo MapInfo(CapacityInfoReply reply) => new(
        reply.Found,
        Guid.TryParse(reply.CourseId, out var id) ? id : Guid.Empty,
        reply.Capacity,
        reply.RegisteredCount,
        reply.RemainingSlots,
        reply.HasAvailableSlot);

    private static SlotMutationOutcome MapMutation(CapacityMutationReply reply) => new(
        reply.Success,
        reply.Message,
        reply.FailureReason == MutationFailureReason.CourseNotFound,
        reply.FailureReason == MutationFailureReason.CourseFull,
        reply.Capacity,
        reply.RegisteredCount,
        reply.RemainingSlots);
}
