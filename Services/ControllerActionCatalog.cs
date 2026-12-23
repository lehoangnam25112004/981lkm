using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace _981lkm.Services;

public sealed record ControllerActionInfo(string ControllerName, string ActionName)
{
    public string Key => $"{ControllerName}:{ActionName}";
}

public sealed class ControllerActionCatalog(IActionDescriptorCollectionProvider actionDescriptors)
{
    public IReadOnlyList<ControllerActionInfo> GetActions()
    {
        return actionDescriptors.ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Where(descriptor =>
                descriptor.EndpointMetadata?.OfType<IAllowAnonymous>().Any() != true &&
                !RolePermissionService.IsAlwaysAllowed(descriptor.ControllerName, descriptor.ActionName))
            .Select(descriptor => new ControllerActionInfo(
                descriptor.ControllerName,
                descriptor.ActionName))
            .DistinctBy(action => action.Key, StringComparer.Ordinal)
            .OrderBy(action => action.ControllerName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(action => action.ActionName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
