using System.Diagnostics;
using FluentValidation;
using Hader.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Hader.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        ProblemDetails problem;
        if (exception is AppException appEx)
        {
            problem = new ProblemDetails
            {
                Status = appEx.StatusCode,
                Title = appEx.ErrorCode,
                Detail = appEx.Message,
                Instance = httpContext.Request.Path
            };
            problem.Extensions["errorCode"] = appEx.ErrorCode;
            problem.Extensions["traceId"] = traceId;
            if (appEx.ValidationErrors is not null)
            {
                problem.Extensions["errors"] = appEx.ValidationErrors;
            }
        }
        else if (exception is ValidationException valEx)
        {
            var errors = valEx.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage).Distinct().ToArray());

            problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Failed",
                Detail = "One or more validation errors occurred.",
                Instance = httpContext.Request.Path
            };
            problem.Extensions["errorCode"] = ErrorCodes.ValidationError;
            problem.Extensions["traceId"] = traceId;
            problem.Extensions["errors"] = errors;
        }
        else
        {
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}. TraceId={TraceId}",
                httpContext.Request.Method, httpContext.Request.Path, traceId);

            problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = _env.IsDevelopment() ? exception.Message : "An unexpected error occurred.",
                Instance = httpContext.Request.Path
            };
            problem.Extensions["errorCode"] = ErrorCodes.InternalError;
            problem.Extensions["traceId"] = traceId;
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
