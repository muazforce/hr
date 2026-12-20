using Microsoft.EntityFrameworkCore;
using socihr_backend.Data;
using socihr_backend.Models;

namespace socihr_backend.Startup;

public static class DatabaseSetup
{
    private const string PoolingOptions =
        "Pooling=true;MaxPoolSize=10;MinPoolSize=0;CommandTimeout=30;Timeout=15;No Reset On Close=true;Max Auto Prepare=0;";

    public static IServiceCollection AddSociHrDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = BuildConnectionString(configuration);
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(5)));
        return services;
    }

    public static string BuildConnectionString(IConfiguration configuration)
    {
        var raw = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "'ConnectionStrings:DefaultConnection' is not set. " +
                "Set the environment variable 'ConnectionStrings__DefaultConnection'.");

        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException("'ConnectionStrings:DefaultConnection' is empty. Set env var 'ConnectionStrings__DefaultConnection'.");

        if (raw.StartsWith("postgres://") || raw.StartsWith("postgresql://"))
            return FromPostgresUri(raw);

        Console.WriteLine("Using key=value connection string.");
        return raw.ToLower().Contains("pooling=") ? raw : raw.TrimEnd(';') + ";" + PoolingOptions;
    }

    private static string FromPostgresUri(string uri)
    {
        var withoutScheme = uri.Replace("postgresql://", "").Replace("postgres://", "");

        var lastAt = withoutScheme.LastIndexOf('@');
        var credentials = withoutScheme[..lastAt];
        var hostSection = withoutScheme[(lastAt + 1)..];

        var firstColon = credentials.IndexOf(':');
        var username = credentials[..firstColon];
        var password = credentials[(firstColon + 1)..];

        var slashIdx = hostSection.IndexOf('/');
        var database = slashIdx >= 0 ? hostSection[(slashIdx + 1)..] : "postgres";
        var hostPort = slashIdx >= 0 ? hostSection[..slashIdx] : hostSection;
        var colonIdx = hostPort.LastIndexOf(':');
        var host = colonIdx >= 0 ? hostPort[..colonIdx] : hostPort;
        var port = colonIdx >= 0 ? hostPort[(colonIdx + 1)..] : "5432";

        Console.WriteLine($"Converted URI → Host={host};Port={port};Database={database};Username={username}");
        return $"Host={host};Port={port};Database={database};Username={username};Password={password};SSL Mode=Require;Trust Server Certificate=true;" + PoolingOptions;
    }

    public static async Task PrepareDatabaseAsync(this WebApplication app, string[] args)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.CanConnectAsync();
            await EnsureDepartmentSchemaAsync(db);
            Console.WriteLine("Database connection: OK");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Database connection FAILED: {ex.Message}");
            if (ex.InnerException != null)
                Console.WriteLine($"   Inner: {ex.InnerException.Message}");
        }

        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await EnsureUserSchemaAsync(db);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"User infrastructure migration warning: {ex.Message}");
        }

        await SeedAdminUserAsync(app, args);
    }

    private static async Task EnsureDepartmentSchemaAsync(AppDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "Department" (
                "DepartmentID" UUID PRIMARY KEY,
                "DepartmentName" TEXT NOT NULL,
                "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_Department_DepartmentName"
            ON "Department" ("DepartmentName");
            """);
    }

    private static async Task EnsureUserSchemaAsync(AppDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Users"
            ADD COLUMN IF NOT EXISTS "DepartmentID" UUID
            REFERENCES "Department"("DepartmentID") ON DELETE SET NULL;
            """);

        await db.Database.ExecuteSqlRawAsync("""
            UPDATE "Users"
            SET "Role" = 'SuperAdmin'
            WHERE "Role" = 'Admin';
            """);

        await db.Database.ExecuteSqlRawAsync("""
            UPDATE "Users"
            SET "Role" = 'DeptAdmin'
            WHERE "Role" IS NULL
               OR BTRIM("Role") = '';
            """);

        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Users"
            ADD COLUMN IF NOT EXISTS "TotpSecret" TEXT,
            ADD COLUMN IF NOT EXISTS "TwoFactorEnabled" BOOLEAN NOT NULL DEFAULT FALSE,
            ADD COLUMN IF NOT EXISTS "FailedLoginAttempts" INTEGER NOT NULL DEFAULT 0,
            ADD COLUMN IF NOT EXISTS "LockoutEnd" TIMESTAMPTZ;
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "SecurityAudit" (
                "AuditID" UUID PRIMARY KEY,
                "UserID" UUID NOT NULL,
                "Username" TEXT NOT NULL DEFAULT '',
                "Action" TEXT NOT NULL,
                "Details" TEXT NOT NULL DEFAULT '',
                "IpAddress" TEXT NOT NULL DEFAULT '',
                "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_SecurityAudit_CreatedAt" ON "SecurityAudit" ("CreatedAt" DESC);
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_SecurityAudit_Action" ON "SecurityAudit" ("Action");
            """);

        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Staff"
            ADD COLUMN IF NOT EXISTS "StaffType" TEXT NOT NULL DEFAULT 'Permanent';
            """);

        Console.WriteLine("User infrastructure: DepartmentID column ensured, Admin→SuperAdmin migrated, StaffType column ensured.");
    }

    private static async Task SeedAdminUserAsync(WebApplication app, string[] args)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var adminPassword = Environment.GetEnvironmentVariable("ADMIN_PASSWORD")
                ?? app.Configuration.GetSection("AdminCredentials")["Password"];
            var admin = await db.Users.FirstOrDefaultAsync(u => u.Username == "admin");
            if (admin != null)
            {
                Console.WriteLine("Admin user already exists, skipping password reset.");
            }
            else if (string.IsNullOrWhiteSpace(adminPassword))
            {
                Console.WriteLine("ADMIN_PASSWORD not set — skipping admin seed. Set it to create the initial admin user.");
            }
            else
            {
                await db.Users.AddAsync(new AppUser
                {
                    UserID = Guid.NewGuid(),
                    Username = "admin",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                    Role = "SuperAdmin"
                });
                await db.SaveChangesAsync();
                Console.WriteLine("Admin user created.");
            }

            if (args.Contains("--seed"))
            {
                Console.WriteLine("Seeding database with dummy data...");
                await SeedData.SeedDummyData(db);
                Console.WriteLine("Database seeded!");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error seeding admin user: {ex}");
            if (ex.InnerException != null)
                Console.WriteLine($"   Inner exception: {ex.InnerException}");
        }
    }
}
