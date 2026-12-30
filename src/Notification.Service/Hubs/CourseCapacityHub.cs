using Microsoft.AspNetCore.SignalR;

namespace Notification.Service.Hubs;

public class CourseCapacityHub : Hub
{
    public const string HubRoute = "/hubs/course-capacity";
    public const string CapacityUpdatedMethod = "CourseCapacityUpdated";

    public Task SubscribeCourse(Guid courseId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, GetCourseGroup(courseId));

    public Task UnsubscribeCourse(Guid courseId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GetCourseGroup(courseId));

    public static string GetCourseGroup(Guid courseId) => $"course:{courseId}";
}
