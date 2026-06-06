using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Security;
using static Zytonaa.Api.Controllers.ControllerHelpers;

namespace Zytonaa.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.ReadAudit)]
[Route("api/admin/audit-logs")]
public sealed class AdminAuditLogsController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? action = null,
        [FromQuery] string? entityName = null,
        [FromQuery] Guid? adminUserId = null,
        CancellationToken cancellationToken = default)
    {
        var query = db.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(x => x.Action.Contains(action));
        }

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            query = query.Where(x => x.EntityName == entityName);
        }

        if (adminUserId.HasValue)
        {
            query = query.Where(x => x.AdminUserId == adminUserId);
        }

        return Ok(await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToPagedAsync(page, pageSize, x => x.ToDto(), cancellationToken));
    }
}
