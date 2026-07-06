using Microsoft.AspNetCore.Http;

namespace LegacyTaskApp.Web.Middleware
{
    public class UserContextMiddleware
    {
        private readonly RequestDelegate _next;

        public UserContextMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var userName = context.User?.Identity?.Name ?? "anonymous";
            context.Items["CurrentUserName"] = userName;
            await _next(context);
        }
    }
}
