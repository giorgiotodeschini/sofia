using IdentityAndStaff.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Infrastructure.Http;

/// <summary>
/// Maps <see cref="StaffDomainException"/> categories to RFC 9457 problem responses:
/// validation 400, forbidden 403, not found 404, conflict 409. Other exceptions are left to the host (500).
/// </summary>
internal sealed class StaffExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not StaffDomainException staffException)
        {
            return false;
        }

        var (status, title) = staffException switch
        {
            ValidationFailedException => (StatusCodes.Status400BadRequest, "Validation failed"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status400BadRequest, "Request rejected"),
        };

        var details = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = staffException.Message,
            Type = $"https://sofia.local/problems/{staffException.ErrorCode}",
        };
        details.Extensions["errorCode"] = staffException.ErrorCode;

        if (staffException is ValidationFailedException validation && validation.Errors.Count > 0)
        {
            details.Extensions["errors"] = validation.Errors;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = details,
        });
    }
}
