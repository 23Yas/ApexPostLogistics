using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ApexPost.Api.Auth;
using ApexPost.Api.DTOs.Auth;
using ApexPost.Core.Application.Interfaces;
using ApexPost.Core.Application.Services;
using ApexPost.Core.Domain;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApexPost.Api.Controllers;

/// <summary>Issues JWT bearer tokens for staff users.</summary>
[ApiController]
[ApiVersionNeutral]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IStaffRepository _staffRepository;
    private readonly JwtTokenService _jwtTokenService;

    /// <summary>Initializes the controller with staff storage and JWT issuance.</summary>
    public AuthController(IStaffRepository staffRepository, JwtTokenService jwtTokenService)
    {
        _staffRepository = staffRepository;
        _jwtTokenService = jwtTokenService;
    }

    /// <summary>Authenticates staff credentials and returns a JWT bearer token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var staff = await _staffRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (staff is not { IsActive: true } || !PasswordHasher.Verify(request.Password, staff.PasswordHash))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Unauthorized",
                Detail = "Invalid email or password",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var role = staff.Role == RoleType.Administrator ? "Admin" : staff.Role.ToString();
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, staff.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, staff.Email),
            new Claim(JwtRegisteredClaimNames.Name, staff.Name),
            new Claim("staffId", staff.Id.ToString()),
            new Claim("branchCode", staff.HomeBranch.Value),
            new Claim(ClaimTypes.Role, role)
        };

        return Ok(new LoginResponse
        {
            AccessToken = _jwtTokenService.CreateToken(claims, TimeSpan.FromHours(8))
        });
    }
}
