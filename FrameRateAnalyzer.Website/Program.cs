using FrameRateAnalyzer.Website;
using FrameRateAnalyzer.Website.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Notificações embaixo, à direita: no alto, cobriam os botões das telas (Load files, Report).
builder.Services.AddMudServices(config =>
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight);

// Os arquivos carregados e os filtros ficam aqui, e não nas telas: o Home só renderiza a tela visível (ViewState),
// e o estado se perderia ao trocar de tela.
builder.Services.AddScoped<CaptureSession>();
builder.Services.AddScoped<ThemeState>();
builder.Services.AddScoped<ViewState>();

// Só para buscar as capturas de exemplo, que são publicadas com o site.
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<SampleCaptures>();

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

await builder.Build().RunAsync();
