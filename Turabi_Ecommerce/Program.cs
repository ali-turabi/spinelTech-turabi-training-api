using System.Globalization;
using Turabi_Ecommerce.BackgroundServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Claims;
using System.Text;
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
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs/system"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },

            OnTokenValidated = async context =>
            {
                var userIdValue = context.Principal?.FindFirst("sub")?.Value;

                if (context.Principal?.Identity is not ClaimsIdentity identity ||
                    !int.TryParse(userIdValue, out var userId) ||
                    !long.TryParse(context.Principal?.FindFirst("iat")?.Value, out _))
                {
                    context.Fail("Invalid token claims.");
                    return;
                }

                var requestAborted = context.HttpContext.RequestAborted;
                try
                {
                    var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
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

                    foreach (var claim in identity.FindAll(ClaimTypes.NameIdentifier).ToArray())
                        identity.RemoveClaim(claim);

                    identity.AddClaim(new Claim(
                        ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)));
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
builder.Services.AddScoped<ISystemHubService, SystemHubService>();
builder.Services.AddSingleton<IFileStorageService, LocalImageStorageService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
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

// Keep exception details in server logs, including during local development.
app.UseExceptionHandler(handler => handler.Run(context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    return context.Response.WriteAsJsonAsync(new { success = false });
}));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
var uploadsRoot = Path.Combine(webRoot, "uploads");
Directory.CreateDirectory(uploadsRoot);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads",
    ContentTypeProvider = new FileExtensionContentTypeProvider(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".jfif"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml"
    }),
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path;
        var headers = context.Context.Response.Headers;
        headers.CacheControl = path.StartsWithSegments("/uploads/defaults") ? "public, max-age=86400" :
            path.StartsWithSegments("/uploads/users") ? "public, no-cache" :
            "public, max-age=31536000, immutable";
        headers.XContentTypeOptions = "nosniff";
    }
});

app.UseRouting();
app.UseCors("AngularLocal");

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<SystemHub>("/hubs/system", options =>
{
    options.CloseOnAuthenticationExpiration = true;
});

app.Run();


