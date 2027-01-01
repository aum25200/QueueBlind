using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using QueueBlind.Application;
using QueueBlind.Infrastructure;
using QueueBlind.API;

var builder = WebApplication.CreateBuilder(args);
var key = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32)
    throw new InvalidOperationException("Configure Jwt__Key with at least 32 bytes.");
var connection = builder.Configuration.GetConnectionString("QueueDb")
    ?? throw new InvalidOperationException("Configure ConnectionStrings__QueueDb.");
builder.Services.AddDbContext<QueueDb>(o => o.UseNpgsql(connection));
builder.Services.AddIdentityCore<ApplicationUser>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 12;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<QueueDb>().AddSignInManager();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = "QueueBlind", ValidateAudience = true, ValidAudience = "QueueBlind",
        ValidateLifetime = true, ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), ClockSkew = TimeSpan.FromSeconds(30)
    };
    o.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<QueueBlind.Infrastructure.ApplicationUser>>();
            var user = await users.FindByIdAsync(context.Principal!.UserId());
            if (user is null || user.LockoutEnd > DateTimeOffset.UtcNow) context.Fail("Account unavailable");
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSignalR();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton(builder.Configuration.GetSection("QueueEngine").Get<QueueOptions>() ?? new QueueOptions());
builder.Services.AddSingleton<QueueEngine>();
builder.Services.AddSingleton<IWaitPredictor, MathematicalWaitPredictor>();
builder.Services.AddScoped<QueueService>();
builder.Services.AddScoped<QueuePublisher>();
builder.Services.AddHostedService<QueueWorker>();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("auth", context => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new()
        { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("device", context => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new()
        { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:4200"];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddHealthChecks();
var app = builder.Build();
app.UseExceptionHandler(error => error.Run(async context =>
{
    var ex = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var conflict = ex is Microsoft.EntityFrameworkCore.DbUpdateException
        { InnerException: Npgsql.PostgresException { SqlState: "23505" } };
    context.Response.StatusCode = conflict ? 409 : 500;
    await context.Response.WriteAsJsonAsync(new { error = conflict ? "A record with these values already exists." : "An unexpected error occurred." });
}));
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<QueueHub>("/hubs/queue");
app.MapHealthChecks("/health");
app.MapGet("/health/ready", async (QueueDb db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct) ? Results.Ok() : Results.StatusCode(503));
app.MapOpenApi();
if (app.Configuration.GetValue<bool>("Database:Migrate"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<QueueDb>().Database.MigrateAsync();
}
using (var scope = app.Services.CreateScope())
{
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Visitor", "Staff", "Administrator" })
        if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
}
if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Seed:Enabled"))
{
    using var scope = app.Services.CreateScope();
    await Seed.Run(scope.ServiceProvider, app.Configuration);
}
if (!app.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(app.Configuration["Bootstrap:AdminEmail"]))
{
    using var scope = app.Services.CreateScope();
    await Bootstrap.Run(scope.ServiceProvider, app.Configuration);
}
app.Run();
public partial class Program { }
