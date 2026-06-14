using System.Security.Claims;
using BOMCraft.Api.Models;
using BOMCraft.Api.Services;

namespace BOMCraft.Api.Middleware;

public class WorkspaceMiddleware
{
    private readonly RequestDelegate _next;

    public WorkspaceMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IWorkspaceContext workspace)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userId = context.User.FindFirstValue("sub")
                ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is not null && workspace is WorkspaceContext wc)
                wc.SetUser(userId);

            var workspaceClaim = context.User.FindFirstValue("workspace_id");
            var roleClaim = context.User.FindFirstValue(ClaimTypes.Role)
                ?? context.User.FindFirstValue("role");
            if (workspaceClaim is not null && Guid.TryParse(workspaceClaim, out var wsId)
                && roleClaim is not null && Enum.TryParse<WorkspaceRole>(roleClaim, out var role)
                && workspace is WorkspaceContext wsc)
            {
                wsc.SetWorkspace(wsId, role);
            }
        }

        await _next(context);
    }
}
