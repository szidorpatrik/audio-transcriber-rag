using System.Text.Json;

namespace Backend.Middlewares;

public class JsonExceptionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (BadHttpRequestException ex) when (ex.InnerException is JsonException jsonException)
        {
            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode = StatusCodes.Status400BadRequest;

            var propertyName = jsonException.Path ?? string.Empty;
            var errorMessage = "Type mismatch.";

            // Check if the error is structural (Root document syntax violation)
            if (string.IsNullOrWhiteSpace(propertyName) || propertyName == "$")
            {
                propertyName = "Payload";
                errorMessage = "Invalid JSON syntax.";
            }
            else
            {
                propertyName = propertyName.Replace("$.", "");
            }
            
            // Format exactly like standard RFC 7807 validation problems
            var problemDetails = new
            {
                type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                title = "One or more validation errors occurred.",
                status = StatusCodes.Status400BadRequest,
                errors = new Dictionary<string, string[]>
                {
                    { propertyName, [errorMessage] }
                }
            };

            await context.Response.WriteAsJsonAsync(problemDetails);
        }
    }
}