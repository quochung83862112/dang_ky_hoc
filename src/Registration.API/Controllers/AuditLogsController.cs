using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Registration.API.Data;
using Registration.API.Models;

namespace Registration.API.Controllers;

[ApiController]
[Route("audit-logs")]
public class AuditLogsController : ControllerBase
{
    private readonly RegistrationDbContext _dbContext;

    public AuditLogsController(RegistrationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AuditLog>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AuditLog>>> GetRecentLogs(
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var capped = Math.Clamp(limit, 1, 200);
        var logs = await _dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(capped)
            .ToListAsync(cancellationToken);

        return Ok(logs);
    }
}
