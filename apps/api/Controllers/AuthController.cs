using BOMCraft.Api.DTOs;
using BOMCraft.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Npgsql;

namespace BOMCraft.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        try
        {
            var (response, errors) = await _auth.RegisterAsync(request);
            return response is null
                ? BadRequest(new { message = "Registration failed", errors })
                : Ok(response);
        }
        catch (Exception ex) when (IsDatabaseUnavailable(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Database unavailable. Start PostgreSQL and try again."
            });
        }
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        try
        {
            var result = await _auth.LoginAsync(request);
            return result is null ? Unauthorized(new { message = "Invalid credentials" }) : Ok(result);
        }
        catch (Exception ex) when (IsDatabaseUnavailable(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Database unavailable. Start PostgreSQL and try again."
            });
        }
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request)
    {
        try
        {
            var result = await _auth.RefreshAsync(request.RefreshToken);
            return result is null ? Unauthorized() : Ok(result);
        }
        catch (Exception ex) when (IsDatabaseUnavailable(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Database unavailable. Start PostgreSQL and try again."
            });
        }
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(RefreshRequest request)
    {
        await _auth.LogoutAsync(request.RefreshToken);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        try
        {
            await _auth.RequestPasswordResetAsync(request.Email);
            return Ok(new { message = "If the email exists, a reset link was sent." });
        }
        catch (Exception ex) when (IsDatabaseUnavailable(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Database unavailable. Start PostgreSQL and try again."
            });
        }
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        try
        {
            var ok = await _auth.ResetPasswordAsync(request);
            return ok ? Ok() : BadRequest(new { message = "Invalid or expired token" });
        }
        catch (Exception ex) when (IsDatabaseUnavailable(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Database unavailable. Start PostgreSQL and try again."
            });
        }
    }

    private static bool IsDatabaseUnavailable(Exception ex) =>
        ex is NpgsqlException ||
        ex.InnerException is NpgsqlException ||
        (ex.Message?.Contains("Failed to connect to 127.0.0.1:5432", StringComparison.OrdinalIgnoreCase) ?? false);
}
