using Microsoft.AspNetCore.Identity;

namespace BOMCraft.Api.Models;

public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<WorkspaceMember> Memberships { get; set; } = new List<WorkspaceMember>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
