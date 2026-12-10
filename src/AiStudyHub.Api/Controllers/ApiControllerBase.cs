using AiStudyHub.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiStudyHub.Api.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected string UserId => User.GetUserId() ?? throw AppException.Unauthorized();

    /// <summary>Kiểm tra policy trên một resource cụ thể (resource-based authorization).</summary>
    protected async Task EnsureAsync(object resource, string policy)
    {
        var auth = HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();
        var result = await auth.AuthorizeAsync(User, resource, policy);
        if (!result.Succeeded) throw AppException.Forbidden();
    }
}
