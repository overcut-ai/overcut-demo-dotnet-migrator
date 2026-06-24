using System;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace LegacyTaskApp.Web.Middleware
{
    // Pitfall: synchronous Invoke(), not InvokeAsync()
    // .NET 8 enforces async middleware; AllowSynchronousIO defaults to false
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next,
            ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        // Pitfall: synchronous signature — must become Task InvokeAsync(HttpContext)
        public void Invoke(HttpContext context)
        {
            var correlationId = context.Request.Headers["X-Correlation-Id"].ToString();
            context.Response.Headers.Add("X-Correlation-Id",
                string.IsNullOrEmpty(correlationId) ? Guid.NewGuid().ToString() : correlationId);
            _logger.LogInformation("Request: {Method} {Path} CorrelationId={Id}",
                context.Request.Method, context.Request.Path, correlationId);
            _next(context);   // calling synchronously
        }
    }
}
