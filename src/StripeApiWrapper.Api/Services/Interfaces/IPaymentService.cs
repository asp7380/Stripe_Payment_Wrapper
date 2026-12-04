using StripeApiWrapper.Api.Contracts;

namespace StripeApiWrapper.Api.Services.Interfaces;

public interface IPaymentService
{
    Task<CreatePaymentResponse> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken);
}
