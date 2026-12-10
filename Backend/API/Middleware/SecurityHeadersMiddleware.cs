namespace API.Middleware;

/// <summary>Baseline secure headers (website.md #29).</summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IWebHostEnvironment _environment;

    public SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment environment)
    {
        _next = next;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        // HSTS is emitted only by UseHsts in non-development HTTPS deployments.
        // Remote listing images and Google sign-in are intentional frontend integrations.
        headers["Content-Security-Policy"] =
            "default-src 'self'; " +
            "script-src 'self' https://accounts.google.com; " +
            "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
            "font-src 'self' https://fonts.gstatic.com data:; " +
            "img-src 'self' https: data: blob:; " +
            "media-src 'self' https: data: blob:; " +
            "connect-src 'self' https: " +
                (_environment.IsDevelopment() ? "http://localhost:* ws://localhost:* " : string.Empty) + "; " +
            "frame-src https://www.openstreetmap.org https://export.openstreetmap.org https://accounts.google.com; " +
            "frame-ancestors 'none'; " +
            "base-uri 'self'; form-action 'self'";
        headers["X-Darcom-Trace"] = context.TraceIdentifier;
        await _next(context);
    }
}
