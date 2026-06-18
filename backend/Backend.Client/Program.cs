using Backend.Client.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// builder.Services.AddScoped(sp => new HttpClient 
// { 
//     BaseAddress = new Uri(builder.Configuration["BACKEND_BASE_URL"] ?? "http://localhost:8080/") 
// });

builder.Services.AddMudServices();
builder.Services.AddScoped<IClientTranscriptService, ClientTranscriptService>();

await builder.Build().RunAsync();
