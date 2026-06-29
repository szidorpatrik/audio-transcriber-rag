using Backend;
using MudBlazor.Services;
using Backend.Components;
using Backend.Data;
using Backend.Endpoints;
using Backend.Services;
using Backend.Client.Services;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Environment Variables
builder.Services.Configure<AppEnvironment>(builder.Configuration.GetSection(nameof(AppEnvironment)));

builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AppEnvironment>>().Value);

var env = new AppEnvironment();

builder.Configuration
    .GetSection(nameof(AppEnvironment))
    .Bind(env);

// Add MudBlazor services
builder.Services.AddMudServices();

// Postgres DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(env.ConnectionString, npgsqlOptions => { npgsqlOptions.UseVector(); }));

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
builder.Services.AddScoped<IMediaProcessor, MediaProcessor>();

// HTTP clients
builder.Services.AddHttpClient<IWhisperEngine, WhisperEngine>();
builder.Services.AddHttpClient<ILlmEngine, LlmEngine>();
builder.Services.AddHttpClient<IClientTranscriptService, ClientTranscriptService>(client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:8080/");
    client.Timeout = TimeSpan.FromMinutes(20);
});

// Background Workers
builder.Services.AddSingleton<ITranscriptQueue, TranscriptQueue>();
builder.Services.AddHostedService<TranscriptProcessingWorker>();

// Multipart Form limits for the API Form Binder (Set to 2 GB)
builder.Services.Configure<FormOptions>(options => { options.MultipartBodyLengthLimit = 2L * 1024 * 1024 * 1024; });

// Kestrel server request limits (Set to 2 GB)
builder.WebHost.ConfigureKestrel(options =>
{
    if (builder.Environment.IsDevelopment()) options.ListenAnyIP(8080);
    options.Limits.MaxRequestBodySize = 2L * 1024 * 1024 * 1024;
});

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
