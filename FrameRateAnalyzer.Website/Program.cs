using FrameRateAnalyzer.Website;
using FrameRateAnalyzer.Website.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices();

// Os arquivos carregados e os filtros ficam aqui, e não nas abas: o MudTabs só renderiza a aba visível,
// e o estado se perderia ao trocar de aba.
builder.Services.AddScoped<CaptureSession>();
builder.Services.AddScoped<ThemeState>();

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

await builder.Build().RunAsync();
