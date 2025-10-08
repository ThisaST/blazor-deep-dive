using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Fluxor;
using Fluxor.Blazor.Web.ReduxDevTools;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Configure detailed logging for deep dive
builder.Logging.SetMinimumLevel(LogLevel.Information);

// Configure HttpClient for API calls (if needed in demos)
builder.Services.AddScoped(sp => new HttpClient 
{ 
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) 
});

// Configure Fluxor for state management with Redux DevTools
builder.Services.AddFluxor(options => 
{
    options.ScanAssemblies(typeof(Program).Assembly);
    // Enable Redux DevTools for time-travel debugging (only in Development)
#if DEBUG
    options.UseReduxDevTools();
#endif
});

// Register DI-based shopping cart service
builder.Services.AddScoped<BlazorWasm.DeepDive.Client.Services.ShoppingCartService>();

var host = builder.Build();

// Log WASM boot completion
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Program");
logger.LogInformation("🚀 Blazor WebAssembly application started at {Time}", DateTime.Now);

await host.RunAsync();
