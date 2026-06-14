using MudBlazor.Services;
using Backend.Client.Pages;
using Backend.Components;
using Backend.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Add MudBlazor services
builder.Services.AddMudServices();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(x =>
{
    x.SwaggerDoc("v1", new()
    {
        Version = "v1",
        Title = "RAG API",
        Description =
            "Create transcripts from any audio/video file.\n" +
            "An AI will answer questions about the content of a transcript."
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.UseSwagger(x => { x.RouteTemplate = "api/docs/{documentName}/swagger.json"; });
    app.UseSwaggerUI(x =>
    {
        x.SwaggerEndpoint("/api/docs/v1/swagger.json", "RAG API V1");
        x.RoutePrefix = "api/docs";
        x.DocumentTitle = "RAG API documentation";
    });
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapTranscriptEndpoints();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Backend.Client._Imports).Assembly);


app.Run();