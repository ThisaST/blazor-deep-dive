using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Configure detailed logging for deep dive
builder.Logging.SetMinimumLevel(LogLevel.Information);

// Configure HttpClient for API calls (if needed in demos)
builder.Services.AddScoped(sp => new HttpClient 
{ 
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) 
});

var host = builder.Build();

// Log WASM boot completion
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Program");
logger.LogInformation("🚀 Blazor WebAssembly application started at {Time}", DateTime.Now);

await host.RunAsync();
