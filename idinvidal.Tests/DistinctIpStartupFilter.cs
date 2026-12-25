using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace idinvidal.Tests;

/// <summary>讓每個請求看似來自不同 IP，避免登入限流影響其他測試。</summary>
public sealed class DistinctIpStartupFilter : IStartupFilter
{
    private int _count;

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            context.Connection.RemoteIpAddress = new IPAddress(Interlocked.Increment(ref _count));
            return nextMiddleware(context);
        });
        next(app);
    };
}
