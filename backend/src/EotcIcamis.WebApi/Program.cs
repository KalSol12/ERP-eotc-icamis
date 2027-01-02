using System.Text;
using System.Text.Json.Serialization;
using EotcIcamis.Infrastructure;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Infrastructure.Seeding;
using EotcIcamis.Infrastructure.Security;
using EotcIcamis.WebApi.Authorization;
using EotcIcamis.WebApi.Endpoints;
using EotcIcamis.WebApi.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Support Render/cloud DATABASE_URL (postgres://user:pass@host:port/db) by converting it into
// Npgsql's ConnectionStrings:Default format before registering DbContexts.
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
if (BuildConnectionStringFromDatabaseUrl(databaseUrl) is { } convertedConnectionString)
{
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:Default"] = convertedConnectionString,
    });
}

// One call wires the module contexts, the security services and every infrastructure service.
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("The 'Jwt' configuration section is missing.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });

builder.Services.AddAuthorization();

var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? string.Empty)
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddPolicy("ConfiguredOrigins", policy =>
        policy.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));
}
// The policy provider builds a policy on demand for each page/action permission, and the handler
// resolves it against the database rather than against token claims (Blueprint sections 5.1-5.2).
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EOTC ICAMIS Church ERP API",
        Version = "v1",
        Description = "Church administration modules with tenant-aware access control.",
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the access token returned by POST /api/auth/login.",
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", document), new List<string>() },
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "EOTC ICAMIS Church ERP API v1");
    options.DocumentTitle = "EOTC ICAMIS Church ERP API";
});

var webRootPath = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
var spaIndexPath = Path.Combine(webRootPath, "index.html");
var hasSpa = File.Exists(spaIndexPath);

// Serve the built React frontend before UnitOfWorkMiddleware so static assets never open DB transactions.
if (hasSpa)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

// Handle CORS preflight requests before UnitOfWorkMiddleware when a separate frontend origin is configured.
if (corsOrigins.Length > 0)
{
    app.UseCors("ConfiguredOrigins");
}

// Wraps every endpoint in one unit of work: a write request commits its business change and its
// audit entry together, and rolls both back if the request fails (Blueprint section 9.5). It runs
// before authentication so that a context resolved during authorization joins the same transaction.
app.UseMiddleware<UnitOfWorkMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", utc = DateTimeOffset.UtcNow }))
    .AllowAnonymous()
    .WithTags("Health")
    .WithSummary("Liveness probe.");

app.MapAuthEndpoints();
app.MapOrganizationEndpoints();
app.MapRbacEndpoints();
app.MapAuditEndpoints();
app.MapPlatformEndpoints();
app.MapWorkflowEndpoints();
app.MapGovernanceEndpoints();
app.MapParishRegistryEndpoints();
app.MapParishRegistryWorkspaceEndpoints();
app.MapWorkforceEndpoints();
app.MapFinanceEndpoints();
app.MapMigrationEndpoints();

if (hasSpa)
{
    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(spaIndexPath);
    }).AllowAnonymous();
}

if (app.Configuration.GetValue("MIGRATE_ON_STARTUP", false))
{
    await ApplyAllMigrationsAsync(app);
}

if (app.Environment.IsDevelopment())
{
    app.MapDevEndpoints();
    await TrySeedAsync(app);
}
else if (app.Configuration.GetValue("SEED_ON_STARTUP", false))
{
    await TrySeedAsync(app);
}

app.Run();

static string? BuildConnectionStringFromDatabaseUrl(string? databaseUrl)
{
    if (string.IsNullOrWhiteSpace(databaseUrl))
    {
        return null;
    }

    if (!databaseUrl.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
        && !databaseUrl.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        return databaseUrl;
    }

    var uri = new Uri(databaseUrl);
    var userInfo = uri.UserInfo.Split(':', 2);
    var username = Uri.UnescapeDataString(userInfo[0]);
    var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
    var sslMode = uri.Query.Contains("sslmode=require", StringComparison.OrdinalIgnoreCase)
        ? Npgsql.SslMode.Require
        : Npgsql.SslMode.Prefer;
    var channelBinding = uri.Query.Contains("channel_binding=require", StringComparison.OrdinalIgnoreCase)
        ? Npgsql.ChannelBinding.Require
        : Npgsql.ChannelBinding.Prefer;
    var isPooler = uri.Host.Contains("-pooler", StringComparison.OrdinalIgnoreCase);

    var csb = new Npgsql.NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = username,
        Password = password,
        SslMode = sslMode,
        ChannelBinding = channelBinding,
    };

    if (isPooler)
    {
        // Avoid prepared-statement/reset incompatibilities on Neon/PgBouncer transaction poolers.
        csb.NoResetOnClose = true;
        csb.MaxAutoPrepare = 0;
    }

    return csb.ConnectionString;
}

static async Task ApplyAllMigrationsAsync(WebApplication app)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    Type[] contextTypes =
    [
        typeof(PlatformDbContext),
        typeof(AuditDbContext),
        typeof(IdentityDbContext),
        typeof(OrganizationDbContext),
        typeof(WorkflowDbContext),
        typeof(GovernanceDbContext),
        typeof(ParishRegistryDbContext),
        typeof(WorkforceDbContext),
        typeof(FinanceDbContext),
    ];

    foreach (var contextType in contextTypes)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
        logger.LogInformation("Applying migrations for {Context}...", contextType.Name);
        await context.Database.MigrateAsync();
    }

    logger.LogInformation("All database migrations applied successfully.");
}

// Seeds the catalogue, the role catalogue and a demo parish on start-up so a fresh database is
// immediately usable. A missing database must not stop the API from starting, hence the catch.
static async Task TrySeedAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        // Apply missing migration for membership status reason column
        await ApplyMembershipStatusReasonMigrationAsync(scope, logger);

        var seeder = scope.ServiceProvider.GetRequiredService<PlatformSeeder>();
        var churchId = await seeder.ProvisionDemoChurchAsync();
        logger.LogInformation("Demo church provisioned with id {ChurchId}.", churchId);
    }
    catch (Exception exception)
    {
        logger.LogWarning(exception, "Skipped demo seeding. Apply the migrations, then POST /api/dev/seed.");
    }
}

static async Task ApplyMembershipStatusReasonMigrationAsync(AsyncServiceScope scope, ILogger logger)
{
    try
    {
        var parishDb = scope.ServiceProvider.GetRequiredService<ParishRegistryDbContext>();
        var connection = parishDb.Database.GetDbConnection();
        await connection.OpenAsync();

        // Check if column exists first
        var checkSql = @"
SELECT column_name 
FROM information_schema.columns 
WHERE table_schema = 'parish_registry' 
AND table_name = 'membership_status_entries' 
AND column_name = 'Reason';
";

        using var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = checkSql;
        var result = await checkCmd.ExecuteScalarAsync();

        if (result == null)
        {
            var sql = @"
ALTER TABLE parish_registry.membership_status_entries
ADD COLUMN ""Reason"" character varying(500);
";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();

            logger.LogInformation("Applied migration: Added Reason column to membership_status_entries");
        }
        else
        {
            logger.LogInformation("Reason column already exists in membership_status_entries");
        }
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Failed to apply membership status reason migration (may already exist)");
    }
}
