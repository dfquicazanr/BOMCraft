using BOMCraft.Api.Models;
using BOMCraft.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace BOMCraft.Api.Authorization;

public static class RolePolicies
{
    public const string Viewer = "Viewer";
    public const string Editor = "Editor";
    public const string Manager = "Manager";
    public const string Admin = "Admin";
}

public class WorkspaceRoleRequirement : IAuthorizationRequirement
{
    public WorkspaceRole MinimumRole { get; }
    public WorkspaceRoleRequirement(WorkspaceRole minimumRole) => MinimumRole = minimumRole;
}

public class WorkspaceRoleHandler : AuthorizationHandler<WorkspaceRoleRequirement>
{
    private readonly IWorkspaceContext _workspace;

    public WorkspaceRoleHandler(IWorkspaceContext workspace) => _workspace = workspace;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        WorkspaceRoleRequirement requirement)
    {
        if (_workspace.Role is { } role && role >= requirement.MinimumRole)
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
