using Billing.Application.UseCases.Charge;
using Billing.Application.UseCases.Refund;
using Microsoft.Extensions.DependencyInjection;

namespace Billing.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IChargeService, ChargeService>();
        services.AddScoped<IRefundService, RefundService>();
        return services;
    }
}
