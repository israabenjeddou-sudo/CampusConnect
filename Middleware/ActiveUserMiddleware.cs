using System.Security.Claims;
using CampusConnect.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusConnect.Middleware;

public sealed class ActiveUserMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        UserManager<User> userManager,
        SignInManager<User> signInManager)
    {
        if (context.Request.Path.StartsWithSegments("/css") ||
            context.Request.Path.StartsWithSegments("/js") ||
            context.Request.Path.StartsWithSegments("/lib") ||
            context.Request.Path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user is null || !user.IsActive)
            {
                await signInManager.SignOutAsync();
                context.User = new ClaimsPrincipal(new ClaimsIdentity());
            }
        }

        await next(context);
    }
}
