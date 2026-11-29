using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RoomReserver.Dtos;
using RoomReserver.Filters;
using RoomReserver.Services;

namespace RoomReserver.Controllers.Api;

[ApiController]
[Route("api/auth")]
[ServiceFilter(typeof(ApiExceptionFilter))]
public class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _users;
    private readonly IJwtTokenService _tokens;

    public AuthController(UserManager<IdentityUser> users, IJwtTokenService tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto request)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null || !await _users.CheckPasswordAsync(user, request.Password))
        {
            return Unauthorized(new { message = "Wrong email or password." });
        }

        var roles = await _users.GetRolesAsync(user);
        var (token, expiresAt) = _tokens.CreateToken(user, roles);

        return Ok(new LoginResponseDto { Token = token, ExpiresAt = expiresAt, Roles = roles.ToList() });
    }
}
