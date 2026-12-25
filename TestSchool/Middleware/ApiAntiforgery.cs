using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace TestSchool.Middleware
{
    public sealed class ApiAntiforgery(RequestDelegate next)
    {
        public async Task InvokeAsync(HttpContext context, IAntiforgery tokens)
        {
            var request = context.Request;
            if (request.Path.StartsWithSegments("/api") && !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method)))
            {
                try
                {
                    await tokens.ValidateRequestAsync(context);
                }
                catch (AntiforgeryValidationException)
                {
                    context.Response.StatusCode = 400;
                    await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = 400, Title = "Проверка безопасности запроса не прошла. Обновите страницу." });
                    return;
                }
            }

            await next(context);
        }
    }
}
