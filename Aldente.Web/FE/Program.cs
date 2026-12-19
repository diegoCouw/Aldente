using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Logging;
using Aldente.Web;
using Aldente.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<PrintSettingsStore>();
builder.Services.AddScoped<CatalogStore>();
builder.Services.AddScoped<QuoteRepository>();
builder.Services.AddScoped<ClientStore>();
builder.Services.AddScoped<AppLogService>();
builder.Services.AddScoped<UpdateCheckService>();

var host = builder.Build();

// Vangt ook onverwerkte .NET-fouten (bv. tijdens renderen) op in het Logboek - voorheen zag je die enkel via
// console.error, nooit in AppLogService (bevinding 15 van de audit van 2026-12-18).
host.Services.GetRequiredService<ILoggerFactory>().AddProvider(new AppLogLoggerProvider(host.Services));

await host.RunAsync();
