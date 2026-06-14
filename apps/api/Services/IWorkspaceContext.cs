using BOMCraft.Api.Models;

namespace BOMCraft.Api.Services;

public interface IWorkspaceContext
{
    string? UserId { get; }
    Guid? WorkspaceId { get; }
    WorkspaceRole? Role { get; }
    void SetWorkspace(Guid workspaceId, WorkspaceRole role);
}

public class WorkspaceContext : IWorkspaceContext
{
    public string? UserId { get; private set; }
    public Guid? WorkspaceId { get; private set; }
    public WorkspaceRole? Role { get; private set; }

    public void SetUser(string userId) => UserId = userId;

    public void SetWorkspace(Guid workspaceId, WorkspaceRole role)
    {
        WorkspaceId = workspaceId;
        Role = role;
    }
}
