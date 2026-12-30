namespace FulboUY.API.Configuration;

internal static class BrowserProtection
{
    // The client loads everything from its own address. The team picture is a blob made in the browser.
    private const string ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' blob: data:; object-src 'none'; base-uri 'none'; " +
        "form-action 'self'; frame-ancestors 'none'";

    /// <summary>Headers that limit what a browser may do with any answer of the app.</summary>
    public static void UseBrowserProtection(this WebApplication app) =>
        app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            // The address of an invitation is what lets people in, so other sites never receive it
            headers["Referrer-Policy"] = "no-referrer";
            // Names, payments and tokens
            if (context.Request.Path.StartsWithSegments("/api")) headers.CacheControl = "no-store";
            return next(context);
        });
}
