
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Services;
using Turabi_Ecommerce.Application.Common.Settings;
using Turabi_Ecommerce.Application.Features.Orders.Notifications;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Services;

namespace Turabi_Ecommerce.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtSettings>(
            configuration.GetSection("JwtSettings"));

        services.AddScoped<ISystemLookupService, SystemLookupService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IOrderNotificationService, OrderNotificationService>();
        services.AddMediatR(cfg =>
                   cfg.RegisterServicesFromAssembly(
                       typeof(DependencyInjection).Assembly));

        return services;
    }


}
