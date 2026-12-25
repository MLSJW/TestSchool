using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TestSchool.Application.Services;

namespace TestSchool.Middleware
{
    public sealed class SchoolExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
        {
            var problem = exception switch
            {
                SchoolException school => new ProblemDetails
                {
                    Status = school.Status,
                    Title = school.Message
                },
                DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation } } => new ProblemDetails
                {
                    Status = 409,
                    Title = "Запись уже существует или используется в других данных."
                },
                _ => null
            };
            if (problem is null)
            {
                return false;
            }

            context.Response.StatusCode = problem.Status!.Value;
            await context.Response.WriteAsJsonAsync(problem, cancellationToken: cancellationToken);
            return true;
        }
    }
}
