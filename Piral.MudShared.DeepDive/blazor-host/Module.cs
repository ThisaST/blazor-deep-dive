using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace BlazorHost;

/// <summary>
/// Service configuration for the shared Blazor runtime.
///
/// Piral.Blazor invokes <see cref="ConfigureServices"/> once while the host
/// pilet is being set up, and registers the results into the SINGLE root
/// service provider that backs the whole Blazor runtime. Because every Blazor
/// pilet attaches to that same runtime, they all resolve the very same
/// MudBlazor services -- most importantly the popover service that drives
/// <c>&lt;MudPopoverProvider /&gt;</c>.
///
/// Rule of thumb: call AddMudServices() here in the host EXACTLY ONCE.
/// Satellite pilets must NOT call it again, or you would register the popover
/// service twice and end up resolving the wrong instance.
/// </summary>
public static class Module
{
    public static void ConfigureServices(IServiceCollection services)
    {
        services.AddMudServices(config =>
        {
            // Optional: shared popover defaults for every pilet.
            config.PopoverOptions.ThrowOnDuplicateProvider = true;
        });
    }
}
