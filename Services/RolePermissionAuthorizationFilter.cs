using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace _981lkm.Services;

public sealed class RolePermissionAuthorizationFilter(RolePermissionService permissionService) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor.EndpointMetadata?.OfType<IAllowAnonymous>().Any() == true)
        {
            await next();
            return;
        }

        if (context.ActionDescriptor is not ControllerActionDescriptor actionDescriptor)
        {
            await next();
            return;
        }

        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new ChallengeResult();
            return;
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            context.Result = new ChallengeResult();
            return;
        }

        if (!await permissionService.IsAllowedAsync(
                user,
                actionDescriptor.ControllerName,
                actionDescriptor.ActionName))
        {
            var request = context.HttpContext.Request;
            var isAjax = request.Headers.XRequestedWith == "XMLHttpRequest";
            if (!isAjax && HttpMethods.IsGet(request.Method) && request.Path == "/" &&
                actionDescriptor.ControllerName == "Home" && actionDescriptor.ActionName == "Index")
            {
                var landingController = await permissionService.GetLandingControllerAsync(user);
                if (landingController is not null)
                {
                    context.Result = new RedirectToActionResult("Index", landingController, null);
                    return;
                }
            }

            context.Result = isAjax
                ? new StatusCodeResult(StatusCodes.Status403Forbidden)
                : new ViewResult
                {
                    ViewName = "~/Views/Account/AccessDenied.cshtml",
                    StatusCode = StatusCodes.Status403Forbidden
                };
            return;
        }

        await next();
    }
}
