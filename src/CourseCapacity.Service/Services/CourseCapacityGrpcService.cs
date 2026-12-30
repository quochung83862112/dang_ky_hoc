using CourseCapacity.Contracts.Grpc;
using Grpc.Core;

namespace CourseCapacity.Service.Services;

public class CourseCapacityGrpcService : CourseCapacityGrpc.CourseCapacityGrpcBase
{
    private readonly ICapacityStore _capacityStore;
    private readonly ILogger<CourseCapacityGrpcService> _logger;

    public CourseCapacityGrpcService(
        ICapacityStore capacityStore,
        ILogger<CourseCapacityGrpcService> logger)
    {
        _capacityStore = capacityStore;
        _logger = logger;
    }

    public override async Task<CapacityInfoReply> CheckCapacity(
        CourseIdRequest request,
        ServerCallContext context)
    {
        if (!Guid.TryParse(request.CourseId, out var courseId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid course_id GUID."));
        }

        var snapshot = await _capacityStore.GetAsync(courseId, context.CancellationToken);
        if (snapshot is null)
        {
            return new CapacityInfoReply
            {
                Found = false,
                CourseId = courseId.ToString(),
                Capacity = 0,
                RegisteredCount = 0,
                RemainingSlots = 0,
                HasAvailableSlot = false
            };
        }

        return ToReply(snapshot);
    }

    public override async Task<GetAllCapacitiesReply> GetAllCapacities(
        GetAllCapacitiesRequest request,
        ServerCallContext context)
    {
        var filterIds = new List<Guid>();
        foreach (var rawId in request.CourseIds)
        {
            if (!Guid.TryParse(rawId, out var parsed))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, $"Invalid course_id GUID: {rawId}"));
            }

            filterIds.Add(parsed);
        }

        var snapshots = await _capacityStore.GetAllAsync(
            filterIds.Count > 0 ? filterIds : null,
            context.CancellationToken);

        var reply = new GetAllCapacitiesReply();
        reply.Items.AddRange(snapshots.Select(ToReply));
        return reply;
    }

    public override async Task<CapacityMutationReply> ReserveSlot(
        CourseIdRequest request,
        ServerCallContext context)
    {
        if (!Guid.TryParse(request.CourseId, out var courseId))
        {
            return new CapacityMutationReply
            {
                Success = false,
                Message = "Invalid course_id GUID.",
                FailureReason = MutationFailureReason.InvalidCourseId,
                CourseId = request.CourseId
            };
        }

        var result = await _capacityStore.TryReserveSlotAsync(courseId, context.CancellationToken);
        _logger.LogInformation(
            "ReserveSlot for {CourseId}: Success={Success}, Error={Error}, Registered={Registered}/{Capacity}",
            courseId,
            result.Success,
            result.Error,
            result.Snapshot?.RegisteredCount,
            result.Snapshot?.Capacity);

        return ToMutationReply(courseId, result);
    }

    public override async Task<CapacityMutationReply> ReleaseSlot(
        CourseIdRequest request,
        ServerCallContext context)
    {
        if (!Guid.TryParse(request.CourseId, out var courseId))
        {
            return new CapacityMutationReply
            {
                Success = false,
                Message = "Invalid course_id GUID.",
                FailureReason = MutationFailureReason.InvalidCourseId,
                CourseId = request.CourseId
            };
        }

        var result = await _capacityStore.TryReleaseSlotAsync(courseId, context.CancellationToken);
        _logger.LogInformation(
            "ReleaseSlot for {CourseId}: Success={Success}, Error={Error}, Registered={Registered}/{Capacity}",
            courseId,
            result.Success,
            result.Error,
            result.Snapshot?.RegisteredCount,
            result.Snapshot?.Capacity);

        return ToMutationReply(courseId, result);
    }

    private static CapacityInfoReply ToReply(CapacitySnapshot snapshot) => new()
    {
        Found = true,
        CourseId = snapshot.CourseId.ToString(),
        Capacity = snapshot.Capacity,
        RegisteredCount = snapshot.RegisteredCount,
        RemainingSlots = snapshot.RemainingSlots,
        HasAvailableSlot = snapshot.HasAvailableSlot
    };

    private static CapacityMutationReply ToMutationReply(Guid courseId, CapacityMutationResult result) => new()
    {
        Success = result.Success,
        Message = result.Message,
        FailureReason = result.Error switch
        {
            CapacityMutationError.None => MutationFailureReason.None,
            CapacityMutationError.CourseNotFound => MutationFailureReason.CourseNotFound,
            CapacityMutationError.CourseFull => MutationFailureReason.CourseFull,
            CapacityMutationError.NoReservedSlots => MutationFailureReason.NoReservedSlots,
            _ => MutationFailureReason.None
        },
        CourseId = courseId.ToString(),
        Capacity = result.Snapshot?.Capacity ?? 0,
        RegisteredCount = result.Snapshot?.RegisteredCount ?? 0,
        RemainingSlots = result.Snapshot?.RemainingSlots ?? 0
    };
}
