namespace BOMCraft.Api.DTOs;

public class RegisterRequest
{
    public string Email { get; set; } = string.Empty;
    public string Passphrase { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? WorkspaceName { get; set; }
}

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Passphrase { get; set; } = string.Empty;
    public Guid? WorkspaceId { get; set; }
}

public class RefreshRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    string UserId,
    string Email,
    string DisplayName,
    Guid WorkspaceId,
    string Role);

public record WorkspaceDto(Guid Id, string Name, string Currency, decimal ElectricityRatePerKwh, decimal DefaultLaborHourlyRate);
public record WorkspaceMemberDto(Guid Id, string UserId, string Email, string DisplayName, string Role);
public class SwitchWorkspaceRequest
{
    public Guid WorkspaceId { get; set; }
}
