using Backend.Client.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices(x =>
{
    x.SnackbarConfiguration = new SnackbarConfiguration
    {
        ShowTransitionDuration = 750,
        VisibleStateDuration = 2500,
        HideTransitionDuration = 2500,
        BackgroundBlurred = true,
        SnackbarVariant = Variant.Outlined,
        IconSize = Size.Small,
        NewestOnTop = true,
        PreventDuplicates = true,
        MaxDisplayedSnackbars = 8,
        ClearAfterNavigation = false,
        PositionClass = Defaults.Classes.Position.TopRight
    };
});
builder.Services.AddTransient<HttpErrorInterceptorHandler>();
builder.Services.AddHttpClient<IClientTranscriptService, ClientTranscriptService>(client =>
{
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
}).AddHttpMessageHandler<HttpErrorInterceptorHandler>();

await builder.Build().RunAsync();
