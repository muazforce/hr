using Microsoft.AspNetCore.HttpOverrides;

namespace socihr_backend.Startup;

public static class MiddlewareSetup
{
    public static WebApplication UseProxyHeadersIfConfigured(this WebApplication app)
    {
        var behindProxy = Environment.GetEnvironmentVariable("SOCIHR_BEHIND_PROXY");
        if (!string.Equals(behindProxy, "true", StringComparison.OrdinalIgnoreCase)) return app;

        var forwarded = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        };
        forwarded.KnownNetworks.Clear();
        forwarded.KnownProxies.Clear();
        app.UseForwardedHeaders(forwarded);
        return app;
    }

    public static WebApplication UseUnhandledExceptionHandler(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            try
            {
                await next();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[500 ERROR] {context.Request.Method} {context.Request.Path}");
                Console.WriteLine($"  Exception : {ex.GetType().Name}");
                Console.WriteLine($"  Message   : {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner     : {ex.InnerException.Message}");
                Console.ResetColor();

                context.Response.StatusCode = 500;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new { message = "An unexpected error occurred. Please try again later." });
            }
        });
        return app;
    }

    public static WebApplication UseStaticFilesWithCaching(this WebApplication app)
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = ctx =>
            {
                var name = ctx.File.Name;
                string cacheControl;
                if (name.Contains('-') && (name.EndsWith(".js") || name.EndsWith(".css") || name.EndsWith(".woff2")))
                    cacheControl = "public, max-age=31536000, immutable";
                else if (name.EndsWith(".svg") || name.EndsWith(".png") || name.EndsWith(".ico"))
                    cacheControl = "public, max-age=86400";
                else
                    cacheControl = "no-cache";
                ctx.Context.Response.Headers.Append("Cache-Control", cacheControl);
            }
        });
        return app;
    }

    public static WebApplication UseTwoFactorGate(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var purpose = context.User.FindFirst("purpose")?.Value;
            if (purpose == "2fa-pending" &&
                !context.Request.Path.StartsWithSegments("/api/auth/2fa/verify", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsJsonAsync(new { message = "Two-factor verification required." });
                return;
            }
            await next();
        });
        return app;
    }

    public static void ProcessLogoInDevelopment(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;
        try
        {
            var root = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), ".."));
            var source = Path.Combine(root, "logo", "socihr.jpg");
            var outputs = new[]
            {
                Path.Combine(root, "logo", "socihr_transparent.png"),
                Path.Combine(root, "socihr-frontend", "public", "logo.png"),
                Path.Combine(root, "socihr-frontend", "public", "favicon.png"),
            };
            Helpers.LogoProcessor.ProcessLogo(source, outputs);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[LogoProcessor Error] {ex.Message}");
        }
    }
}
