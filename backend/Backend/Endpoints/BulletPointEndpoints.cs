using Microsoft.EntityFrameworkCore;
using Backend.Data;
using Backend.DTOs;
using Backend.Mappers;
using Backend.Filters;

namespace Backend.Endpoints;

public static class BulletPointEndpoints
{
    public static IEndpointRouteBuilder MapBulletPointEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/bulletpoints")
            .WithTags("Bulletpoints");

        group.MapGet("/", GetBulletpoints);
        group.MapGet("/{id:guid}", GetBulletPointById);

        group.MapPost("/", CreateBulletpoint)
            .AddEndpointFilter<ValidationFilter<BulletPointCreateRequest>>();

        return app;
    }

    // GET all transcripts
    public static async Task<IResult> GetBulletpoints(AppDbContext db)
    {
        var bulletPoints = await db.BulletPoints.AsNoTracking().ToListAsync();
        var response = bulletPoints.Select(t => t.ToResponse());
        return Results.Ok(response);
    }

    // GET a single bulletpoint by ID
    public static async Task<IResult> GetBulletPointById(Guid id, AppDbContext db)
    {
        var bulletPoint = await db.BulletPoints
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        return bulletPoint is null
            ? Results.NotFound()
            : Results.Ok(bulletPoint.ToResponse());
    }

    public static async Task<IResult> CreateBulletpoint(BulletPointCreateRequest request, AppDbContext db)
    {
        try
        {
            var newBulletPoint = request.ToEntity();

            db.BulletPoints.Add(newBulletPoint);
            await db.SaveChangesAsync();

            var response = newBulletPoint.ToResponse();

            return Results.Created($"/api/bulletpoints/{response.Id}", response);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error creating bullet point");
        }
    }
}
