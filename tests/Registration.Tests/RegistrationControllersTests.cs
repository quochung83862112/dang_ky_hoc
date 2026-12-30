using Microsoft.AspNetCore.Mvc;
using Registration.API.Controllers;
using Registration.API.Services;
using Shared.Contracts.DTOs;

namespace Registration.Tests;

public class RegistrationControllersTests
{
    [Fact]
    public async Task CoursesController_ReturnsOkAndNotFoundAppropriately()
    {
        var courseId = Guid.NewGuid();
        var stub = new StubRegistrationService
        {
            Courses =
            [
                new CourseDto(courseId, "SE301", "Microservices", 3, null, true, 30, 5, 25)
            ]
        };

        var controller = new CoursesController(stub);

        var allResult = await controller.GetCourses(CancellationToken.None);
        var okAll = Assert.IsType<OkObjectResult>(allResult.Result);
        var list = Assert.IsAssignableFrom<IReadOnlyList<CourseDto>>(okAll.Value);
        Assert.Single(list);
        Assert.Equal(25, list[0].RemainingSlots);

        var foundResult = await controller.GetCourseById(courseId, CancellationToken.None);
        Assert.IsType<OkObjectResult>(foundResult.Result);

        var missingResult = await controller.GetCourseById(Guid.NewGuid(), CancellationToken.None);
        Assert.IsType<NotFoundObjectResult>(missingResult.Result);
    }

    [Fact]
    public async Task RegistrationsController_MapsCreatedConflictAndNotFound()
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var regDto = new RegistrationDto(
            Guid.NewGuid(), studentId, "SV001", "Nguyễn Văn An",
            courseId, "AI401", "Applied AI", 3, "Registered",
            DateTimeOffset.UtcNow, null, 2, 1, 1);

        var stub = new StubRegistrationService
        {
            RegisterResult = OperationResult<RegistrationDto>.Ok(regDto),
            CancelResult = OperationResult<RegistrationDto>.Ok(regDto with { Status = "Cancelled" })
        };

        var controller = new RegistrationsController(stub);

        var created = await controller.CreateRegistration(
            new CreateRegistrationRequest(studentId, courseId),
            CancellationToken.None);
        Assert.IsType<CreatedAtActionResult>(created.Result);

        stub.RegisterResult = OperationResult<RegistrationDto>.Fail(OperationErrorKind.Conflict, "Full");
        var conflict = await controller.CreateRegistration(
            new CreateRegistrationRequest(studentId, courseId),
            CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(conflict.Result);

        var cancelled = await controller.CancelRegistration(regDto.Id, CancellationToken.None);
        var okCancelled = Assert.IsType<OkObjectResult>(cancelled.Result);
        var returnedDto = Assert.IsType<RegistrationDto>(okCancelled.Value);
        Assert.Equal("Cancelled", returnedDto.Status);
    }

    [Fact]
    public async Task StudentsController_ReturnsStudentRegistrations_OrNotFound()
    {
        var studentId = Guid.NewGuid();
        var stub = new StubRegistrationService
        {
            StudentRegistrationsResult = OperationResult<IReadOnlyList<RegistrationDto>>.Ok([])
        };
        var controller = new StudentsController(stub);

        var ok = await controller.GetStudentRegistrations(studentId, false, CancellationToken.None);
        Assert.IsType<OkObjectResult>(ok.Result);

        stub.StudentRegistrationsResult = OperationResult<IReadOnlyList<RegistrationDto>>.Fail(
            OperationErrorKind.NotFound, "Missing student");
        var missing = await controller.GetStudentRegistrations(studentId, false, CancellationToken.None);
        Assert.IsType<NotFoundObjectResult>(missing.Result);
    }

    private sealed class StubRegistrationService : IRegistrationService
    {
        public IReadOnlyList<CourseDto> Courses { get; init; } = [];
        public OperationResult<RegistrationDto> RegisterResult { get; set; } =
            OperationResult<RegistrationDto>.Fail(OperationErrorKind.NotFound, "Not configured");
        public OperationResult<RegistrationDto> CancelResult { get; set; } =
            OperationResult<RegistrationDto>.Fail(OperationErrorKind.NotFound, "Not configured");
        public OperationResult<IReadOnlyList<RegistrationDto>> StudentRegistrationsResult { get; set; } =
            OperationResult<IReadOnlyList<RegistrationDto>>.Ok([]);

        public Task<IReadOnlyList<CourseDto>> GetCoursesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Courses);

        public Task<CourseDto?> GetCourseByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Courses.FirstOrDefault(c => c.Id == id));

        public Task<OperationResult<RegistrationDto>> RegisterAsync(CreateRegistrationRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(RegisterResult);

        public Task<OperationResult<RegistrationDto>> CancelRegistrationAsync(Guid registrationId, CancellationToken cancellationToken = default) =>
            Task.FromResult(CancelResult);

        public Task<OperationResult<IReadOnlyList<RegistrationDto>>> GetStudentRegistrationsAsync(Guid studentId, bool includeCancelled = false, CancellationToken cancellationToken = default) =>
            Task.FromResult(StudentRegistrationsResult);

        public Task<IReadOnlyList<StudentDto>> GetStudentsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<StudentDto>>([]);
    }
}
