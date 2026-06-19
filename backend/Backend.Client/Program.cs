using Backend.Client.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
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
        PreventDuplicates = false,
        MaxDisplayedSnackbars = 4,
        ClearAfterNavigation = false,
        PositionClass = Defaults.Classes.Position.BottomRight
    };
});

builder.Services.AddHttpClient<IClientTranscriptService, ClientTranscriptService>(client =>
{
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
});

await builder.Build().RunAsync();
