using Turabi_Ecommerce.BackgroundServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Claims;
using System.Text;
using MediatR;
using Turabi_Ecommerce.Application;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Settings;
using Turabi_Ecommerce.DataAccess;
using Turabi_Ecommerce.DataAccess.Persistence;
using Turabi_Ecommerce.Hubs;
using Turabi_Ecommerce.Services;

var builder = WebApplication.CreateBuilder(args);

var jwtSettings = builder.Configuration
    .GetSection("JwtSettings")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JwtSettings configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey) ||
    Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < 32 ||
    string.IsNullOrWhiteSpace(jwtSettings.Issuer) ||
    string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException("Invalid JWT configuration.");
}

// Authentication + JWT
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = "sub"
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                if (builder.Environment.IsDevelopment())
                    Console.WriteLine("JWT AUTHENTICATION FAILED: " + context.Exception.Message);
                return Task.CompletedTask;
            },

            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) &&
                    (path.StartsWithSegments("/hubs/orders") || path.StartsWithSegments("/hubs/notifications")))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },

            OnChallenge = context =>
            {
                if (builder.Environment.IsDevelopment())
                    Console.WriteLine("JWT CHALLENGE: " +
                        (context.AuthenticateFailure?.Message ?? "No authentication details"));
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var userIdValue = context.Principal?.FindFirst("sub")?.Value;
                var sessionIdValue = context.Principal?.FindFirst("sid")?.Value;
                if (builder.Environment.IsDevelopment())
                {
                    Console.WriteLine($"JWT UserId: {userIdValue}");
                    Console.WriteLine($"JWT SessionId: {sessionIdValue}");
                }

                if (!int.TryParse(userIdValue, out var userId) ||
                    !Guid.TryParse(sessionIdValue, out var sessionId))
                {
                    if (builder.Environment.IsDevelopment())
                        Console.WriteLine("JWT ERROR: Invalid token claims.");
                    context.Fail("Invalid token claims.");
                    return;
                }

                var requestAborted = context.HttpContext.RequestAborted;
                try
                {
                    var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                    var now = DateTime.UtcNow;
                    var session = await db.UserSessions.AsNoTracking()
                        .Where(x => x.Id == sessionId &&
                                       x.UserId == userId &&
                                       x.RevokedAt == null &&
                                       !x.IsDeleted &&
                                       !x.User.IsDeleted &&
                                       x.RefreshTokens.Any(t => !t.IsDeleted && t.RevokedAt == null && t.ExpiresAt > now))
                        .Select(x => new { x.LastActivityAt })
                        .FirstOrDefaultAsync(requestAborted);

                    if (builder.Environment.IsDevelopment())
                        Console.WriteLine($"JWT Session Active: {session is not null}");

                    if (session is null)
                    {
                        if (builder.Environment.IsDevelopment())
                            Console.WriteLine("JWT ERROR: Session is revoked or invalid.");
                        context.Fail("Session is revoked or invalid.");
                        return;
                    }

                    var user = await db.Users.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.Id == userId && !x.IsDeleted && x.IsActive,
                            requestAborted);
                    if (user is null)
                    {
                        context.Fail("User is invalid.");
                        return;
                    }

                    var lookupService = context.HttpContext.RequestServices
                        .GetRequiredService<ISystemLookupService>();
                    string roleName;
                    try
                    {
                        roleName = await lookupService.GetRequiredRoleNameAsync(
                            user.Role, requestAborted);
                    }
                    catch (InvalidOperationException)
                    {
                        context.Fail("User role is invalid or inactive.");
                        return;
                    }

                    var tokenRole = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
                    if (!string.Equals(tokenRole, roleName, StringComparison.Ordinal))
                    {
                        context.Fail("Token role does not match the user role.");
                        return;
                    }
                    var interval = Math.Clamp(builder.Configuration.GetValue("Sessions:ActivityIntervalMinutes", 5), 1, 1440);
                    var cutoff = now.AddMinutes(-interval);
                    if (session.LastActivityAt is null || session.LastActivityAt <= cutoff)
                    {
                        await db.UserSessions.Where(s => s.Id == sessionId && s.RevokedAt == null &&
                                (s.LastActivityAt == null || s.LastActivityAt <= cutoff))
                            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.LastActivityAt, now), requestAborted);
                    }

                    if (builder.Environment.IsDevelopment())
                        Console.WriteLine("JWT SUCCESS: Authentication passed.");
                }
                catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
                {
                    // The browser disconnected while authentication was in progress.
                    context.NoResult();
                }
            }
        };
    });
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularLocal", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
      .AllowAnyHeader()
      .AllowAnyMethod()
      .AllowCredentials();
    });
});

builder.Services.AddAuthorization();
builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();
builder.Services.AddSingleton<IFileStorageService, LocalImageStorageService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddHostedService<LowStockBackgroundService>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your JWT Access Token"
    });
    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Serve the storefront and its assets on the API origin.
var imageRoot = LocalImageStorageService.ImageRoot(app.Environment, app.Configuration);
var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(webRoot);
var storefrontFiles = new StorefrontFileProvider(new PhysicalFileProvider(webRoot), Path.GetFileName(imageRoot));
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = storefrontFiles });
app.UseStaticFiles(new StaticFileOptions { FileProvider = storefrontFiles });

var imageContentTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
imageContentTypes.Mappings[".jfif"] = "image/jpeg";

foreach (var folder in new[] { "products", "categories", "banners", "defaults" })
{
    var directory = folder == "defaults" ? Path.Combine(webRoot, "uploads", folder) : Path.Combine(imageRoot, folder);
    Directory.CreateDirectory(directory);
    app.UseStaticFiles(new StaticFileOptions
    {
        ContentTypeProvider = imageContentTypes,
        FileProvider = new PublicImageFileProvider(new PhysicalFileProvider(directory), folder == "defaults"),
        RequestPath = $"/uploads/{folder}",
        OnPrepareResponse = context =>
        {
            context.Context.Response.Headers.CacheControl = folder == "defaults"
                ? "public, max-age=86400" : "public, max-age=31536000, immutable";
            context.Context.Response.Headers.XContentTypeOptions = "nosniff";
        }
    });
}

app.UseRouting();
app.UseCors("AngularLocal");

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<OrdersHub>("/hubs/orders", options =>
{
    options.CloseOnAuthenticationExpiration = true;
});

app.MapHub<NotificationsHub>("/hubs/notifications", options =>
{
    options.CloseOnAuthenticationExpiration = true;
});

app.Run();


