using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace LegacyTaskApp.Web.Middleware
{
    // Pitfall: IHttpContextAccessor injected into middleware constructor.
    // In .NET 8, HttpContext is already available via the HttpContext parameter;
    // injecting IHttpContextAccessor into middleware constructors is a known misuse.
    public class UserContextMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserContextMiddleware(RequestDelegate next,
            IHttpContextAccessor httpContextAccessor)  // ← pitfall
        {
            _next = next;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var userName = _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? "anonymous";
            context.Items["CurrentUserName"] = userName;
            await _next(context);
        }
    }
}
