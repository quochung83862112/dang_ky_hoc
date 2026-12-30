using CourseCapacity.Contracts.Grpc;
using CourseCapacity.Service.Services;
using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;

namespace Capacity.Tests;

public class CourseCapacityGrpcServiceTests
{
    private static CourseCapacityGrpcService CreateService(InMemoryCapacityStore store) =>
        new(store, NullLogger<CourseCapacityGrpcService>.Instance);

    [Fact]
    public async Task CheckCapacity_ReturnsInfo_WhenCourseExists()
    {
        var courseId = Guid.NewGuid();
        var store = new InMemoryCapacityStore([(courseId, 30, 12)]);
        var service = CreateService(store);

        var reply = await service.CheckCapacity(
            new CourseIdRequest { CourseId = courseId.ToString() },
            TestServerCallContext.Create());

        Assert.True(reply.Found);
        Assert.Equal(30, reply.Capacity);
        Assert.Equal(12, reply.RegisteredCount);
        Assert.Equal(18, reply.RemainingSlots);
        Assert.True(reply.HasAvailableSlot);
    }

    [Fact]
    public async Task CheckCapacity_ThrowsInvalidArgument_WhenGuidInvalid()
    {
        var service = CreateService(new InMemoryCapacityStore([]));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            service.CheckCapacity(
                new CourseIdRequest { CourseId = "not-a-guid" },
                TestServerCallContext.Create()));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
    }

    [Fact]
    public async Task ReserveAndReleaseSlot_UpdatesRemainingSlots_AndRejectsWhenFull()
    {
        var courseId = Guid.NewGuid();
        var store = new InMemoryCapacityStore([(courseId, 2, 0)]);
        var service = CreateService(store);
        var ctx = TestServerCallContext.Create();
        var req = new CourseIdRequest { CourseId = courseId.ToString() };

        var first = await service.ReserveSlot(req, ctx);
        Assert.True(first.Success);
        Assert.Equal(1, first.RegisteredCount);
        Assert.Equal(1, first.RemainingSlots);

        var second = await service.ReserveSlot(req, ctx);
        Assert.True(second.Success);
        Assert.Equal(2, second.RegisteredCount);
        Assert.Equal(0, second.RemainingSlots);

        var third = await service.ReserveSlot(req, ctx);
        Assert.False(third.Success);
        Assert.Equal(MutationFailureReason.CourseFull, third.FailureReason);
        Assert.Equal(0, third.RemainingSlots);

        var release = await service.ReleaseSlot(req, ctx);
        Assert.True(release.Success);
        Assert.Equal(1, release.RegisteredCount);
        Assert.Equal(1, release.RemainingSlots);
    }

    [Fact]
    public async Task ReserveSlot_UnderConcurrency_NeverExceedsCapacity()
    {
        var courseId = Guid.NewGuid();
        var store = new InMemoryCapacityStore([(courseId, 3, 0)]);
        var service = CreateService(store);

        var tasks = Enumerable.Range(0, 12)
            .Select(_ => service.ReserveSlot(
                new CourseIdRequest { CourseId = courseId.ToString() },
                TestServerCallContext.Create()));

        var results = await Task.WhenAll(tasks);

        Assert.Equal(3, results.Count(r => r.Success));
        Assert.Equal(9, results.Count(r => !r.Success && r.FailureReason == MutationFailureReason.CourseFull));
    }

    private sealed class InMemoryCapacityStore : ICapacityStore
    {
        private readonly Lock _lock = new();
        private readonly Dictionary<Guid, (int Capacity, int Registered)> _data = new();

        public InMemoryCapacityStore(IEnumerable<(Guid CourseId, int Capacity, int Registered)> seed)
        {
            foreach (var item in seed)
            {
                _data[item.CourseId] = (item.Capacity, item.Registered);
            }
        }

        public Task<CapacitySnapshot?> GetAsync(Guid courseId, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult(_data.TryGetValue(courseId, out var entry)
                    ? new CapacitySnapshot(courseId, entry.Capacity, entry.Registered)
                    : null);
            }
        }

        public Task<IReadOnlyList<CapacitySnapshot>> GetAllAsync(
            IReadOnlyCollection<Guid>? courseIds = null,
            CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                var query = _data.AsEnumerable();
                if (courseIds is { Count: > 0 })
                {
                    query = query.Where(kv => courseIds.Contains(kv.Key));
                }

                IReadOnlyList<CapacitySnapshot> list = query
                    .Select(kv => new CapacitySnapshot(kv.Key, kv.Value.Capacity, kv.Value.Registered))
                    .ToList();

                return Task.FromResult(list);
            }
        }

        public Task<CapacityMutationResult> TryReserveSlotAsync(Guid courseId, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                if (!_data.TryGetValue(courseId, out var entry))
                {
                    return Task.FromResult(new CapacityMutationResult(
                        false, CapacityMutationError.CourseNotFound, "Not found", null));
                }

                if (entry.Registered >= entry.Capacity)
                {
                    return Task.FromResult(new CapacityMutationResult(
                        false, CapacityMutationError.CourseFull, "Full",
                        new CapacitySnapshot(courseId, entry.Capacity, entry.Registered)));
                }

                entry.Registered++;
                _data[courseId] = entry;
                return Task.FromResult(new CapacityMutationResult(
                    true, CapacityMutationError.None, "Reserved",
                    new CapacitySnapshot(courseId, entry.Capacity, entry.Registered)));
            }
        }

        public Task<CapacityMutationResult> TryReleaseSlotAsync(Guid courseId, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                if (!_data.TryGetValue(courseId, out var entry))
                {
                    return Task.FromResult(new CapacityMutationResult(
                        false, CapacityMutationError.CourseNotFound, "Not found", null));
                }

                if (entry.Registered <= 0)
                {
                    return Task.FromResult(new CapacityMutationResult(
                        false, CapacityMutationError.NoReservedSlots, "Empty",
                        new CapacitySnapshot(courseId, entry.Capacity, entry.Registered)));
                }

                entry.Registered--;
                _data[courseId] = entry;
                return Task.FromResult(new CapacityMutationResult(
                    true, CapacityMutationError.None, "Released",
                    new CapacitySnapshot(courseId, entry.Capacity, entry.Registered)));
            }
        }
    }

    private sealed class TestServerCallContext : ServerCallContext
    {
        public static TestServerCallContext Create() => new();
        protected override string MethodCore => "test";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "peer";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => new();
        protected override CancellationToken CancellationTokenCore => CancellationToken.None;
        protected override Metadata ResponseTrailersCore => new();
        protected override Status StatusCore { get; set; }
        protected override WriteOptions? WriteOptionsCore { get; set; }
        protected override AuthContext AuthContextCore => new(null, new Dictionary<string, List<AuthProperty>>());
        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) =>
            throw new NotSupportedException();
        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
    }
}
