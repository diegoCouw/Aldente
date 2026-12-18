using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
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

await builder.Build().RunAsync();
