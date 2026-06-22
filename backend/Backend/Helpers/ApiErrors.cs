namespace Backend.Helpers;

public static class ApiErrors
{
    public static IResult NotFound(string message) =>
        Results.Problem(
            title: "Not Found",
            detail: message,
            statusCode: StatusCodes.Status404NotFound);

    public static IResult BadRequest(string message) =>
        Results.Problem(
            title: "Bad Request",
            detail: message,
            statusCode: StatusCodes.Status400BadRequest);

    public static IResult ServerError(string message, string? title = "Server Error") =>
        Results.Problem(
            title: title,
            detail: message,
            statusCode: StatusCodes.Status500InternalServerError);
}
