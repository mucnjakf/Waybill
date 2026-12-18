using Microsoft.Extensions.DependencyInjection;

namespace Waybill.Billing.Application;

public static class BillingApplication
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers Billing's use case, the payment steps, the handlers of other modules' payment
        /// requests and the handler of the events that settle a payment.
        /// </summary>
        public IServiceCollection AddBillingApplication()
        {
            services.AddScoped<GetPayment>();
            services.AddScoped<PaymentAuthorizer>();
            services.AddScoped<AuthorizePaymentHandler>();
            services.AddScoped<VoidPaymentHandler>();
            services.AddScoped<PaymentSettlement>();
            return services;
        }
    }
}
