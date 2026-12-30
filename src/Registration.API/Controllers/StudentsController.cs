using Microsoft.AspNetCore.Mvc;
using Registration.API.Services;
using Shared.Contracts.DTOs;

namespace Registration.API.Controllers;

[ApiController]
[Route("students")]
public class StudentsController : ControllerBase
{
    private readonly IRegistrationService _registrationService;

    public StudentsController(IRegistrationService registrationService)
    {
        _registrationService = registrationService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StudentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentDto>>> GetStudents(CancellationToken cancellationToken)
    {
        var students = await _registrationService.GetStudentsAsync(cancellationToken);
        return Ok(students);
    }

    [HttpGet("{studentId:guid}/registrations")]
    [ProducesResponseType<IReadOnlyList<RegistrationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<RegistrationDto>>> GetStudentRegistrations(
        Guid studentId,
        [FromQuery] bool includeCancelled = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _registrationService.GetStudentRegistrationsAsync(
            studentId,
            includeCancelled,
            cancellationToken);

        if (!result.Success)
        {
            return result.ErrorKind switch
            {
                OperationErrorKind.NotFound => NotFound(new { message = result.ErrorMessage }),
                _ => Problem(result.ErrorMessage)
            };
        }

        return Ok(result.Value);
    }
}
