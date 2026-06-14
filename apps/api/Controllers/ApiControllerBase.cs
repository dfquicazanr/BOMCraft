using BOMCraft.Api.Models;
using BOMCraft.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BOMCraft.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected IWorkspaceContext Workspace => HttpContext.RequestServices.GetRequiredService<IWorkspaceContext>();

    protected Guid RequireWorkspaceId() =>
        Workspace.WorkspaceId ?? throw new UnauthorizedAccessException("No workspace context");

    protected WorkspaceRole RequireRole(WorkspaceRole minimum)
    {
        if (Workspace.Role is null || Workspace.Role.Value < minimum)
            throw new UnauthorizedAccessException($"Requires {minimum} role");
        return Workspace.Role.Value;
    }
}
