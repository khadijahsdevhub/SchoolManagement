using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SchoolManagementASPBackend.Exceptions
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            _logger.LogError(
                exception,
                "An exception occurred. Exception type: {ExceptionType}",
                exception.GetType().FullName);

            var (statusCode, title, detail) = exception switch
            {
                AttendanceBatchException attendance =>
                    (attendance.StatusCode, Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(attendance.StatusCode), attendance.Message),

                BulkCourseOfferingException bulk =>
                    (bulk.StatusCode, Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(bulk.StatusCode), bulk.Message),
               
                ArgumentException =>
                    (StatusCodes.Status400BadRequest,
                    "Bad Request",
                    exception.Message),


                ResourceNotFoundException =>
                    (StatusCodes.Status404NotFound,
                    "Resource Not Found",
                    exception.Message),

                InvalidResourceIdException =>
               (StatusCodes.Status400BadRequest,
               "Bad Request",
               exception.Message),

                InvalidResourceException =>
               (StatusCodes.Status400BadRequest,
               "Bad Request",
               exception.Message),

                DuplicateResourceException =>
                    (StatusCodes.Status409Conflict,
                    "Duplicate Resource",
                    exception.Message),

                UnauthorizedAccessException =>
                    (StatusCodes.Status401Unauthorized,
                    "Unauthorized Access",
                    exception.Message),

                ResourceHasActiveRecords =>
                (StatusCodes.Status409Conflict,
                "Resource Has Active Records",
                exception.Message),

                FacultyHasDepartmentsException =>
                    (StatusCodes.Status409Conflict,
                    "Faculty Has Departments",
                    exception.Message),


                DbUpdateConcurrencyException =>
                    (StatusCodes.Status409Conflict,
                     "Concurrency Conflict",
                     "The result was changed by another request. Refresh and retry."),

                InvalidOperationException =>
                    (StatusCodes.Status409Conflict,
                     "Invalid Operation",
                     exception.Message),


                ForbiddenAccessException =>
                (StatusCodes.Status403Forbidden,
                "Forbidden Access",
                exception.Message),

                _ =>
                    (StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    "An unexpected error occurred while processing your request.")
            };

            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = "application/problem+json";

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            };

            if (exception is DuplicateCurriculumPlacementException placementConflict)
                problemDetails.Extensions["courseIds"] = placementConflict.CourseIds;
            if (exception is AttendanceBatchException attendanceError)
                problemDetails.Extensions["rowErrors"] = attendanceError.Errors;
            if (exception is BulkCourseOfferingException bulkError)
                problemDetails.Extensions["courseIds"] = bulkError.CourseIds;

            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                cancellationToken);

            return true;
        }
    }
}
