using Backend.Data;
using Backend.DTOs;
using Backend.Filters;
using Backend.Mappers;
using Microsoft.EntityFrameworkCore;

namespace Backend.Endpoints;

public static class BulletPointEndpoints
{
    public static IEndpointRouteBuilder MapBulletPointEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/bulletpoints")
            .WithTags("Bullet Points");

        group.MapGet("/", GetBulletPoints)
            .Produces<IEnumerable<BulletPointResponse>>();

        group.MapGet("/{id:guid}", GetBulletPointById)
            .Produces<BulletPointResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateBulletPoint)
            .AddEndpointFilter<ValidationFilter<BulletPointCreateRequest>>()
            .Produces<BulletPointResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapPut("/{id:guid}", UpdateBulletPoint)
            .AddEndpointFilter<ValidationFilter<BulletPointUpdateRequest>>()
            .Produces<BulletPointResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapDelete("/{id:guid}", DeleteBulletPoint)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return app;
    }

    // GET all transcripts
    public static async Task<IResult> GetBulletPoints(AppDbContext db)
    {
        var bulletPoints = await db.BulletPoints
            .AsNoTracking()
            .Where(x => x.DeletedAt == null)
            .ToListAsync();

        var response = bulletPoints.Select(t => t.ToResponse());
        return Results.Ok(response);
    }

    // GET a single bullet point by ID
    public static async Task<IResult> GetBulletPointById(Guid id, AppDbContext db)
    {
        var bulletPoint = await db.BulletPoints
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);

        return bulletPoint is null
            ? Results.NotFound(new { Message = "Bullet point not found." })
            : Results.Ok(bulletPoint.ToResponse());
    }

    public static async Task<IResult> CreateBulletPoint(BulletPointCreateRequest request, AppDbContext db)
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
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error creating bullet point.");
        }
    }

    public static async Task<IResult> UpdateBulletPoint(Guid id, BulletPointUpdateRequest request, AppDbContext db)
    {
        try
        {
            var bulletPoint = await db.BulletPoints.FindAsync(id);
            if (bulletPoint?.DeletedAt is null)
            {
                return Results.NotFound(new { Message = "Bullet point not found." });
            }

            bulletPoint.Title = request.Title;
            bulletPoint.Content = request.Content;
            bulletPoint.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync();
            return Results.Ok(bulletPoint.ToResponse());
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error updating bullet point.");
        }
    }

    public static async Task<IResult> DeleteBulletPoint(Guid id, AppDbContext db)
    {
        try
        {
            var bulletPoint = await db.BulletPoints.FindAsync(id);
            if (bulletPoint is null || bulletPoint.DeletedAt is not null)
            {
                return Results.NotFound(new { Message = "Bullet point not found." });
            }

            db.BulletPoints.Remove(bulletPoint);
            await db.SaveChangesAsync();

            return Results.NoContent();
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error deleting bullet point.");
        }
    }
}
