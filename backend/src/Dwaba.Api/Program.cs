using System.Text;
using System.Text.Json.Serialization;
using Dwaba.Api.Auth;
using Dwaba.Api.Configuration;
using Dwaba.Api.Data;
using Dwaba.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
builder.Services.Configure<OtpOptions>(builder.Configuration.GetSection(OtpOptions.Section));
builder.Services.Configure<UploadOptions>(builder.Configuration.GetSection(UploadOptions.Section));
builder.Services.Configure<AdminSeedOptions>(builder.Configuration.GetSection(AdminSeedOptions.Section));

// Fail fast in production if no strong signing key is configured.
var jwtCheck = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
if (!builder.Environment.IsDevelopment() && (string.IsNullOrWhiteSpace(jwtCheck.Key) || jwtCheck.Key.Length < 32))
    throw new InvalidOperationException("Jwt:Key must be set to a strong secret (>= 32 chars) outside Development.");

var provider = builder.Configuration["Database:Provider"] ?? "Postgres";
builder.Services.AddDbContext<AppDbContext>(opt =>
{
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        var sqlite = builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=App_Data/dwaba.dev.db";
        // Ensure the folder for a relative SQLite file exists, so EnsureCreated/Migrate can open it.
        var dataSource = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(sqlite).DataSource;
        var dir = Path.GetDirectoryName(Path.Combine(builder.Environment.ContentRootPath, dataSource));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        opt.UseSqlite(sqlite);
    }
    else
    {
        opt.UseNpgsql(builder.Configuration.GetConnectionString("Postgres"));
    }
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddSingleton<ImageProcessor>();
builder.Services.AddScoped<IOtpSender, ConsoleOtpSender>();
builder.Services.AddScoped<OtpService>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<CurrentUser>();

builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
// Bind the validation parameters from the same IOptions<JwtOptions> the token service signs with,
// resolved after all configuration sources are applied, so signing and validation keys can't diverge.
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtAccessor) =>
    {
        var o = jwtAccessor.Value;
        var key = string.IsNullOrWhiteSpace(o.Key) ? "dev-only-insecure-signing-key-change-me-0123456789abcdef" : o.Key;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
            ValidIssuer = o.Issuer, ValidAudience = o.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
await DatabaseInitializer.InitializeAsync(app);

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}

// The public demo can be looked at but not changed: sign-in codes are shown on screen there, so any
// visitor can open any demo account. Only the built-in demo numbers may sign in, so nobody leaves a real one.
if (app.Configuration.GetValue<bool>("Demo:ViewOnly"))
{
    app.Use(async (ctx, next) =>
    {
        var path = ctx.Request.Path;
        if (path.StartsWithSegments("/api/auth/request-otp") || path.StartsWithSegments("/api/auth/verify-otp"))
        {
            ctx.Request.EnableBuffering(bufferThreshold: 4096, bufferLimit: 4096);
            var body = await new StreamReader(ctx.Request.Body, leaveOpen: true).ReadToEndAsync();
            ctx.Request.Body.Position = 0;
            if (System.Text.RegularExpressions.Regex.IsMatch(body, "\"phone\"\\s*:\\s*\"(?:\\+233|0)20000\\d{4}\"", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                await next();
                return;
            }
        }
        else if (HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method) || HttpMethods.IsOptions(ctx.Request.Method))
        {
            await next();
            return;
        }
        const string why = "This is a view-only demo. Use one of the demo accounts; changes are switched off.";
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        await ctx.Response.WriteAsJsonAsync(new { message = why, error = why, title = why, detail = why });
    });
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
var site = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html");
if (File.Exists(site)) app.MapGet("/", () => Results.File(site, "text/html"));
else app.MapGet("/", () => Results.Content(
    "<!doctype html><meta charset=utf-8><title>Dwaba API</title>" +
    "<style>body{font-family:system-ui;max-width:640px;margin:48px auto;padding:0 16px;color:#2a1a10}" +
    "a{color:#8a5a2b}</style><h1>Dwaba API</h1>" +
    "<p>Farmer-to-bulk-buyer marketplace backend. The mobile app (Expo) and admin web (React) are separate clients.</p>" +
    "<ul><li><a href=\"/swagger\">API docs (Swagger)</a></li><li><a href=\"/health\">Health</a></li>" +
    "<li><a href=\"/api/listings\">Browse listings (JSON)</a></li></ul>", "text/html"));
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "dwaba" }));

app.Run();

public partial class Program; // for the integration test host
