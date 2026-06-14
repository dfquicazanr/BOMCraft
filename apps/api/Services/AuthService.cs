using BOMCraft.Api.Configuration;
using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BOMCraft.Api.Services;

public interface IAuthService
{
    Task<(AuthResponse? Response, IEnumerable<string>? Errors)> RegisterAsync(RegisterRequest request);
    Task<AuthResponse?> LoginAsync(LoginRequest request);
    Task<AuthResponse?> RefreshAsync(string refreshToken);
    Task LogoutAsync(string refreshToken);
    Task RequestPasswordResetAsync(string email);
    Task<bool> ResetPasswordAsync(ResetPasswordRequest request);
}

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly JwtSettings _jwt;
    private readonly IEmailSender _email;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        ITokenService tokens,
        IOptions<JwtSettings> jwt,
        IEmailSender email)
    {
        _userManager = userManager;
        _db = db;
        _tokens = tokens;
        _jwt = jwt.Value;
        _email = email;
    }

    public async Task<(AuthResponse? Response, IEnumerable<string>? Errors)> RegisterAsync(RegisterRequest request)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null) return (null, new[] { "Email already registered" });

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName
        };

        var result = await _userManager.CreateAsync(user, request.Passphrase);
        if (!result.Succeeded)
            return (null, result.Errors.Select(e => e.Description));

        var workspace = new Workspace
        {
            Name = request.WorkspaceName ?? $"{request.DisplayName}'s Workspace",
            ElectricityRatePerKwh = 0.15m,
            Currency = "USD",
            DefaultLaborHourlyRate = 25m
        };
        _db.Workspaces.Add(workspace);
        _db.WorkspaceMembers.Add(new WorkspaceMember
        {
            WorkspaceId = workspace.Id,
            UserId = user.Id,
            Role = WorkspaceRole.Admin
        });
        await _db.SaveChangesAsync();

        var tokens = await IssueTokensAsync(user, workspace.Id, WorkspaceRole.Admin);
        return (tokens, null);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null) return null;
        if (!await _userManager.CheckPasswordAsync(user, request.Passphrase)) return null;

        var membership = await _db.WorkspaceMembers
            .Where(m => m.UserId == user.Id)
            .OrderBy(m => m.JoinedAt)
            .FirstOrDefaultAsync();

        if (membership is null) return null;

        var workspaceId = request.WorkspaceId ?? membership.WorkspaceId;
        var role = await GetRoleAsync(user.Id, workspaceId);
        if (role is null) return null;

        return await IssueTokensAsync(user, workspaceId, role.Value);
    }

    public async Task<AuthResponse?> RefreshAsync(string refreshToken)
    {
        var hash = _tokens.HashToken(refreshToken);
        var stored = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null);

        if (stored is null || stored.ExpiresAt <= DateTime.UtcNow) return null;

        stored.RevokedAt = DateTime.UtcNow;

        var membership = await _db.WorkspaceMembers
            .Where(m => m.UserId == stored.UserId)
            .OrderBy(m => m.JoinedAt)
            .FirstAsync();

        var response = await IssueTokensAsync(stored.User, membership.WorkspaceId,
            (await GetRoleAsync(stored.UserId, membership.WorkspaceId))!.Value);
        await _db.SaveChangesAsync();
        return response;
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = _tokens.HashToken(refreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (stored is not null)
        {
            stored.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task RequestPasswordResetAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null) return;

        var (raw, hash) = _tokens.GenerateRefreshToken();
        _db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = hash,
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        });
        await _db.SaveChangesAsync();
        await _email.SendPasswordResetAsync(user.Email!, raw);
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var hash = _tokens.HashToken(request.Token);
        var token = await _db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UsedAt == null);

        if (token is null || token.ExpiresAt <= DateTime.UtcNow) return false;

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(token.User);
        var result = await _userManager.ResetPasswordAsync(token.User, resetToken, request.NewPassword);
        if (!result.Succeeded) return false;

        token.UsedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    private async Task<AuthResponse?> IssueTokensAsync(ApplicationUser user, Guid workspaceId, WorkspaceRole role)
    {
        var (raw, hash) = _tokens.GenerateRefreshToken();
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = hash,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays)
        });
        await _db.SaveChangesAsync();

        return new AuthResponse(
            _tokens.GenerateAccessToken(user, workspaceId, role),
            raw,
            user.Id,
            user.Email!,
            user.DisplayName,
            workspaceId,
            role.ToString());
    }

    private async Task<WorkspaceRole?> GetRoleAsync(string userId, Guid workspaceId)
    {
        var member = await _db.WorkspaceMembers
            .FirstOrDefaultAsync(m => m.UserId == userId && m.WorkspaceId == workspaceId);
        return member?.Role;
    }
}
