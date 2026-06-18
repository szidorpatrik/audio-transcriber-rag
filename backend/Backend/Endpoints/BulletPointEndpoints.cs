using Backend.Client.DTOs;
using Backend.DTOs;
using Backend.Filters;
using Backend.Services;

namespace Backend.Endpoints;

public static class BulletPointEndpoints
{
    public static IEndpointRouteBuilder MapBulletPointEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/bulletpoints")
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

    public static async Task<IResult> GetBulletPoints(IBulletPointService bulletPointService, CancellationToken ct)
    {
        var response = await bulletPointService.GetAllBulletPointsAsync(ct);
        return Results.Ok(response);
    }

    public static async Task<IResult> GetBulletPointById(Guid id, IBulletPointService bulletPointService,
        CancellationToken ct)
    {
        var response = await bulletPointService.GetBulletPointByIdAsync(id, ct);
        return response is null
            ? Results.NotFound(new { Message = "Bullet point not found." })
            : Results.Ok(response);
    }

    public static async Task<IResult> CreateBulletPoint(
        BulletPointCreateRequest request,
        IBulletPointService bulletPointService,
        CancellationToken ct)
    {
        try
        {
            var response = await bulletPointService.CreateBulletPointAsync(request, ct);
            return Results.Created($"/bulletpoints/{response.Id}", response);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error creating bullet point.");
        }
    }

    public static async Task<IResult> UpdateBulletPoint(
        Guid id,
        BulletPointUpdateRequest request,
        IBulletPointService bulletPointService,
        CancellationToken ct)
    {
        try
        {
            var response = await bulletPointService.UpdateBulletPointAsync(id, request, ct);
            return response is null
                ? Results.NotFound(new { Message = "Bullet point not found." })
                : Results.Ok(response);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error updating bullet point.");
        }
    }

    public static async Task<IResult> DeleteBulletPoint(Guid id, IBulletPointService bulletPointService,
        CancellationToken ct)
    {
        try
        {
            var succeeded = await bulletPointService.DeleteBulletPointAsync(id, ct);
            return !succeeded
                ? Results.NotFound(new { Message = "Bullet point not found." })
                : Results.NoContent();
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error deleting bullet point.");
        }
    }
}
