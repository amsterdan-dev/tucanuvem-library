using System.ComponentModel.DataAnnotations;
using CompanyName.MyMeetings.API.Configuration.Authorization;
using CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Configuration.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompanyName.MyMeetings.API.Modules.UserAccess;

[ApiController]
[Route("api/userAccess/session")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SessionsController(IMeetingSessions sessions, IAntiforgery antiforgery, ILogger<SessionsController> logger) : ControllerBase
{
    [HttpGet("csrf", Name = "getCsrf")]
    [ProducesResponseType(typeof(CsrfTokenResponse), StatusCodes.Status200OK)]
    [AllowAnonymous]
    [NoPermissionRequired]
    public ActionResult<CsrfTokenResponse> GetCsrf() =>
        Ok(new CsrfTokenResponse(antiforgery.GetAndStoreTokens(HttpContext).RequestToken));

    [HttpPost("login", Name = "signIn")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [AllowAnonymous]
    [NoPermissionRequired]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var signedIn = await sessions.SignIn(request.Login, request.Password);
        logger.LogInformation("Sign-in completed with success {SignedIn}", signedIn);

        return signedIn ? NoContent() : Unauthorized();
    }

    [HttpPost("logout", Name = "signOut")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [Authorize]
    [NoPermissionRequired]
    public async Task<IActionResult> Logout()
    {
        await sessions.SignOut();
        return NoContent();
    }
}

public sealed record LoginRequest(
    [Required, StringLength(100)] string Login,
    [Required] string Password);

public sealed record CsrfTokenResponse(string Token);
