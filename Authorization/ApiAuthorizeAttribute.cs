using Microsoft.AspNetCore.Authorization;

namespace SchoolHomeworkTracking.Authorization;

public sealed class ApiAuthorizeAttribute : AuthorizeAttribute
{
    public ApiAuthorizeAttribute()
    {
        AuthenticationSchemes = "Identity.Application,Bearer";
    }
}
