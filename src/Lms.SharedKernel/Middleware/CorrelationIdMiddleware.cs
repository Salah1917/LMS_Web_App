using Lms.SharedKernel.Correlation;
using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace Lms.SharedKernel.Middleware;

/// <summary>
/// Middleware that assigns or propagates <c>X-Request-Id</c>, stores it in the
/// ambient <see cref="ICorrelationContext"/>, echoes it on the response, and
/// enriches Serilog log context so every log line carries the correlation id.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    private const string RequestIdHeader = "X-Request-Id";
    private const string ResponseIdHeader = "X-Request-Id";

    private readonly RequestDelegate _next;
    private readonly ICorrelationContext _correlationContext;
    private readonly ICorrelationIdFactory _correlationIdFactory;

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ICorrelationContext correlationContext,
        ICorrelationIdFactory correlationIdFactory)
    {
        _next = next;
        _correlationContext = correlationContext;
        _correlationIdFactory = correlationIdFactory;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[RequestIdHeader].FirstOrDefault()
            ?? _correlationIdFactory.Create();

        _correlationContext.SetCorrelationId(correlationId);

        try
        {
            using (LogContext.PushProperty("CorrelationId", correlationId))
            {
                context.Response.OnStarting(() =>
                {
                    if (!context.Response.Headers.ContainsKey(ResponseIdHeader))
                    {
                        context.Response.Headers[ResponseIdHeader] = correlationId;
                    }

                    return Task.CompletedTask;
                });

                await _next(context);
            }
        }
        finally
        {
            _correlationContext.Clear();
        }
    }
}
