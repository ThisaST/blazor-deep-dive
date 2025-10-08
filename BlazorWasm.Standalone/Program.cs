using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using BlazorWasm.Standalone;
using Fluxor;
using Fluxor.Blazor.Web.ReduxDevTools;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Configure Fluxor for state management with Redux DevTools
builder.Services.AddFluxor(options => 
{
    options.ScanAssemblies(typeof(Program).Assembly);
    // Enable Redux DevTools for time-travel debugging
#if DEBUG
    options.UseReduxDevTools();
#endif
});

var host = builder.Build();

// Log WASM startup
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Program");
logger.LogInformation("🚀 Standalone Blazor WASM with Fluxor started at {Time}", DateTime.Now);

await host.RunAsync();
