
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Services;
using Turabi_Ecommerce.Application.Common.Settings;

namespace Turabi_Ecommerce.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtSettings>(
            configuration.GetSection("JwtSettings"));

        services.AddSingleton<NotificationTemplateCache>();
        services.AddScoped<NotificationTemplates>();
        services.AddScoped<ISystemLookupService, SystemLookupService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddMediatR(cfg =>
                   cfg.RegisterServicesFromAssembly(
                       typeof(DependencyInjection).Assembly));

        return services;
    }


}
