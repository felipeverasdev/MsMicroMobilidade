using MicroMob.Core.Models.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MicroMob.API.Middlewares;

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var (statusCode, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Resource Not Found"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Access Denied"),
            ConflictException => (StatusCodes.Status409Conflict, "Resource Conflict"),
            DomainException => (StatusCodes.Status400BadRequest, "Business Rule Violation"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid Request"),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error")
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = statusCode == StatusCodes.Status500InternalServerError
                ? "Ocorreu um erro inesperado, tente novamente."
                : exception.Message,
            Instance = httpContext.Request.Path
        };

        if (exception is DomainException domainException && !string.IsNullOrWhiteSpace(domainException.ParamName))
        {
            problemDetails.Extensions["field"] = domainException.ParamName;
        }
        else if (exception is ArgumentException argumentException && !string.IsNullOrWhiteSpace(argumentException.ParamName))
        {
            problemDetails.Extensions["field"] = argumentException.ParamName;
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }
}
