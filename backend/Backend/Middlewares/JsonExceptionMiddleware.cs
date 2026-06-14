using System.Text.Json;

namespace Backend.Middlewares;

public class JsonExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public JsonExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BadHttpRequestException ex) when (ex.InnerException is JsonException jsonException)
        {
            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode = StatusCodes.Status400BadRequest;

            // Extract the json path property name safely (e.g., "$.fileName" -> "fileName")
            var propertyName = jsonException.Path?.Replace("$.", "") ?? "Payload";

            // Format exactly like standard RFC 7807 validation problems
            var problemDetails = new
            {
                type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                title = "One or more validation errors occurred.",
                status = StatusCodes.Status400BadRequest,
                errors = new Dictionary<string, string[]>
                {
                    { propertyName, new[] { "Invalid type." } }
                }
            };

            await context.Response.WriteAsJsonAsync(problemDetails);
        }
    }
}