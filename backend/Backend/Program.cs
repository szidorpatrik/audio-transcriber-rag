using MudBlazor.Services;
using Backend.Components;
using Backend.Data;
using Backend.Endpoints;
using Backend.Services;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using Microsoft.OpenApi;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Environment Variables
builder.Configuration.AddEnvironmentVariables();

// Add MudBlazor services
builder.Services.AddMudServices();

// Postgres DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

// Validators
builder.Services.AddValidatorsFromAssemblyContaining<Backend.Validators.TranscriptCreateRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<Backend.Validators.TranscriptUpdateRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<Backend.Validators.BulletPointCreateRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<Backend.Validators.BulletPointUpdateRequestValidator>();

// Services
builder.Services.AddScoped<ITranscriptService, TranscriptService>();
builder.Services.AddScoped<IBulletPointService, BulletPointService>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(x =>
{
    x.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "RAG API",
        Description =
            "Create transcripts from any audio/video file.\n" +
            "An AI will answer questions about the content of a transcript."
    });
});

var app = builder.Build();

// Database migrations
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
    catch (Exception e)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(e, "An error occurred while migrating the database.");
    }
}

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
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

// Middlewares
app.UseMiddleware<Backend.Middlewares.JsonExceptionMiddleware>();

// Map Endpoints
var apiGroupV1 = app.MapGroup("/api/v1");
apiGroupV1.MapTranscriptEndpoints();
apiGroupV1.MapBulletPointEndpoints();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Backend.Client._Imports).Assembly);

app.Run();
