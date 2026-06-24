using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Backend.Client.Models;
using MudBlazor;

namespace Backend.Client.Services;

public sealed class HttpErrorInterceptorHandler(ISnackbar snackbar) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode) return response;
            
            var snippet = string.Empty;
            try
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(errorContent))
                {
                    var problem = JsonSerializer.Deserialize<RfcProblemDetails>(errorContent,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                    if (problem is not null)
                    {
                        // Validation error
                        if (problem.Errors is not null && problem.Errors.Count > 0)
                        {
                            foreach (var kvp in problem.Errors)
                            {
                                foreach (var message in kvp.Value)
                                {
                                    snackbar.Add($"{kvp.Key}: {message}", Severity.Error);
                                }
                            }

                            return response;
                        }

                        if (!string.IsNullOrWhiteSpace(problem.Detail))
                        {
                            snippet = problem.Detail;
                        }
                        // Fallback to Title if Detail is empty
                        else if (!string.IsNullOrWhiteSpace(problem.Title))
                        {
                            snippet = problem.Title;
                        }
                    }
                }
            }
            catch
            {
                // If the body isn't valid JSON or stream reading fails
                snippet = string.Empty;
            }

            // If the body didn't yield a string message
            if (string.IsNullOrWhiteSpace(snippet))
            {
                snippet =
                    $"{(int)response.StatusCode} ({response.ReasonPhrase})";
            }

            snackbar.Add(snippet, Severity.Error);
            return response;
        }
        catch (Exception ex)
        {
            snackbar.Add($"Network Error: ({ex.Message})", Severity.Error);
            throw;
        }
    }
}
