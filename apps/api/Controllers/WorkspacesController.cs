using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using BOMCraft.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Controllers;

[Authorize]
[Route("api/workspaces")]
public class WorkspacesController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly ICurrencyConversionService _fx;

    public WorkspacesController(AppDbContext db, ITokenService tokens, ICurrencyConversionService fx)
    {
        _db = db;
        _tokens = tokens;
        _fx = fx;
    }

    [HttpGet]
    public async Task<ActionResult<List<WorkspaceDto>>> List()
    {
        var userId = Workspace.UserId!;
        var workspaces = await _db.WorkspaceMembers
            .Where(m => m.UserId == userId)
            .Include(m => m.Workspace)
            .Select(m => new WorkspaceDto(
                m.Workspace.Id, m.Workspace.Name, m.Workspace.Currency,
                m.Workspace.ElectricityRatePerKwh, m.Workspace.DefaultLaborHourlyRate))
            .ToListAsync();
        return Ok(workspaces);
    }

    [HttpGet("current")]
    public async Task<ActionResult<WorkspaceDto>> Current()
    {
        var wsId = RequireWorkspaceId();
        var ws = await _db.Workspaces.FindAsync(wsId);
        return ws is null ? NotFound() : Ok(new WorkspaceDto(
            ws.Id, ws.Name, ws.Currency, ws.ElectricityRatePerKwh, ws.DefaultLaborHourlyRate));
    }

    [HttpPut("settings")]
    public async Task<ActionResult<WorkspaceSettingsDto>> UpdateSettings(UpdateWorkspaceSettingsRequest request)
    {
        RequireRole(WorkspaceRole.Admin);
        var ws = await _db.Workspaces.FindAsync(RequireWorkspaceId());
        if (ws is null) return NotFound();
        var normalizedCurrency = _fx.Normalize(request.Currency);
        if (!_fx.IsSupported(normalizedCurrency))
        {
            return BadRequest(new { error = "Supported currencies are USD and COP." });
        }
        ws.ElectricityRatePerKwh = request.ElectricityRatePerKwh;
        ws.Currency = normalizedCurrency;
        ws.DefaultLaborHourlyRate = request.DefaultLaborHourlyRate;
        await _db.SaveChangesAsync();
        return Ok(new WorkspaceSettingsDto(ws.ElectricityRatePerKwh, ws.Currency, ws.DefaultLaborHourlyRate));
    }

    [HttpGet("members")]
    public async Task<ActionResult<List<WorkspaceMemberDto>>> Members()
    {
        RequireRole(WorkspaceRole.Admin);
        var wsId = RequireWorkspaceId();
        var members = await _db.WorkspaceMembers
            .Where(m => m.WorkspaceId == wsId)
            .Include(m => m.User)
            .Select(m => new WorkspaceMemberDto(
                m.Id, m.UserId, m.User.Email!, m.User.DisplayName, m.Role.ToString()))
            .ToListAsync();
        return Ok(members);
    }

    [HttpPost("switch")]
    public async Task<ActionResult<AuthResponse>> Switch(SwitchWorkspaceRequest request)
    {
        var userId = Workspace.UserId!;
        var member = await _db.WorkspaceMembers
            .Include(m => m.User)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.WorkspaceId == request.WorkspaceId);
        if (member is null) return Forbid();

        return Ok(new AuthResponse(
            _tokens.GenerateAccessToken(member.User, member.WorkspaceId, member.Role),
            string.Empty,
            member.UserId,
            member.User.Email!,
            member.User.DisplayName,
            member.WorkspaceId,
            member.Role.ToString()));
    }
}
