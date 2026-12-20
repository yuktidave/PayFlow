using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.Exceptions;

namespace PayFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>The user id stored in the JWT "sub" claim.</summary>
    protected int CurrentUserId =>
        int.TryParse(User.FindFirstValue("sub"), out var id)
            ? id
            : throw new AuthenticationFailedException("The access token does not contain a user id.");
}
