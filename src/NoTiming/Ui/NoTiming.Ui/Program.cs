using System.Reflection;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using NC.Application.Configurations;
using NC.Application.Environments;
using NoTiming.Ui;
using NoTiming.Ui.Application;
using NoTiming.Ui.Application.Configuration;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

var localhostSettings = LocalhostSettings.FileFor(
    builder.HostEnvironment.BaseAddress,
    builder.HostEnvironment.Environment
);
if (localhostSettings != null)
{
    builder.Configuration.AddEmbeddedJsonFile(localhostSettings, optional: true, typeof(App).Assembly);
}

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(new NEnvironment(builder.HostEnvironment.Environment));
builder.Services.AddNoTimingUi(builder.Configuration);
builder.Services.AddNoTimingUiApplication(
    builder.Configuration,
    builder.HostEnvironment.BaseAddress,
    Assembly.GetExecutingAssembly()
);

Console.WriteLine($"ASPNETCORE_ENVIRONMENT: {Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}");
Console.WriteLine(
    $"WasmApplicationEnvironmentName: {Environment.GetEnvironmentVariable("WasmApplicationEnvironmentName")}"
);

var host = builder.Build();
await host.RunAsync();
