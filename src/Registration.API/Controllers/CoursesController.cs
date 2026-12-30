using Microsoft.AspNetCore.Mvc;
using Registration.API.Services;
using Shared.Contracts.DTOs;

namespace Registration.API.Controllers;

[ApiController]
[Route("courses")]
public class CoursesController : ControllerBase
{
    private readonly IRegistrationService _registrationService;

    public CoursesController(IRegistrationService registrationService)
    {
        _registrationService = registrationService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CourseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CourseDto>>> GetCourses(CancellationToken cancellationToken)
    {
        var courses = await _registrationService.GetCoursesAsync(cancellationToken);
        return Ok(courses);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDto>> GetCourseById(Guid id, CancellationToken cancellationToken)
    {
        var course = await _registrationService.GetCourseByIdAsync(id, cancellationToken);
        if (course is null)
        {
            return NotFound(new { message = $"Không tìm thấy lớp học phần {id}." });
        }

        return Ok(course);
    }
}
