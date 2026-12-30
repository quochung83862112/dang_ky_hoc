using Microsoft.AspNetCore.Mvc;
using Registration.API.Services;
using Shared.Contracts.DTOs;

namespace Registration.API.Controllers;

[ApiController]
[Route("registrations")]
public class RegistrationsController : ControllerBase
{
    private readonly IRegistrationService _registrationService;

    public RegistrationsController(IRegistrationService registrationService)
    {
        _registrationService = registrationService;
    }

    [HttpPost]
    [ProducesResponseType<RegistrationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationDto>> CreateRegistration(
        [FromBody] CreateRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _registrationService.RegisterAsync(request, cancellationToken);
        if (!result.Success)
        {
            return result.ErrorKind switch
            {
                OperationErrorKind.Validation => BadRequest(new { message = result.ErrorMessage }),
                OperationErrorKind.NotFound => NotFound(new { message = result.ErrorMessage }),
                OperationErrorKind.Conflict => Conflict(new { message = result.ErrorMessage }),
                _ => Problem(result.ErrorMessage)
            };
        }

        return CreatedAtAction(
            nameof(StudentsController.GetStudentRegistrations),
            "Students",
            new { studentId = result.Value!.StudentId },
            result.Value);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<RegistrationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationDto>> CancelRegistration(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _registrationService.CancelRegistrationAsync(id, cancellationToken);
        if (!result.Success)
        {
            return result.ErrorKind switch
            {
                OperationErrorKind.NotFound => NotFound(new { message = result.ErrorMessage }),
                OperationErrorKind.Conflict => Conflict(new { message = result.ErrorMessage }),
                _ => Problem(result.ErrorMessage)
            };
        }

        return Ok(result.Value);
    }
}
