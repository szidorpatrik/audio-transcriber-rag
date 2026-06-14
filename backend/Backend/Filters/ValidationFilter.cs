using FluentValidation;

namespace Backend.Filters;

public class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        // Search the request arguments for the object matching our generic target type

        if (context.Arguments.FirstOrDefault(x => x is T) is not T argToValidate)
        {
            return Results.BadRequest("Required request payload was missing or structurally malformed.");
        }

        var validationResult = await validator.ValidateAsync(argToValidate);

        if (!validationResult.IsValid)
        {
            // Converts FluentValidation failures into standard RFC 7807 Problem Details
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        // Everything is clean! Proceed to the main endpoint method
        return await next(context);
    }
}