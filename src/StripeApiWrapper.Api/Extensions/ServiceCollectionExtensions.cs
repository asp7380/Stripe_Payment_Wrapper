using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using StripeApiWrapper.Api.Data;
using StripeApiWrapper.Api.Options;
using StripeApiWrapper.Api.Services;
using StripeApiWrapper.Api.Services.Interfaces;

namespace StripeApiWrapper.Api.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers everything that is NOT an endpoint. Carter auto-discovers the
    /// <see cref="Carter.ICarterModule"/> route modules (via <c>AddCarter()</c>);
    /// this method is the single place for the manually-wired services behind
    /// them - Stripe clients, options, the EF Core DbContext, the Scrutor-scanned
    /// payment services, and Swagger.
    /// </summary>
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<StripeOptions>()
            .Bind(configuration.GetSection("Stripe"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IStripeClient>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<StripeOptions>>().Value;
            return new StripeClient(options.SecretKey);
        });

        services.AddScoped(sp => new PaymentIntentService(sp.GetRequiredService<IStripeClient>()));
        services.AddScoped(sp => new CustomerService(sp.GetRequiredService<IStripeClient>()));
        services.AddScoped<IStripeCustomerService, StripeCustomerService>();
        services.AddScoped<ILocalCustomerStore, LocalCustomerStore>();

        // Any class implementing IPaymentService is registered scoped automatically.
        services.Scan(scan => scan
            .FromAssemblyOf<IPaymentService>()
            .AddClasses(classes => classes.AssignableTo<IPaymentService>())
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.AddScoped<IStripeEventReader, StripeEventReader>();
        services.AddHttpClient<IFulfillmentNotifier, HttpFulfillmentNotifier>();

        // The API owns a StripeService Postgres DB for local Customer/Address records.
        services.AddDbContext<StripeServiceDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("StripeService")));

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        return services;
    }
}
