using PaymentGateway.Api.Models.Requests;

namespace PaymentGateway.Api.Services;

public interface IBankService
{
    Task<BankResponse> ProcessPaymentAsync(PostPaymentRequest request);
}

public class BankResponse
{
    public bool Authorized { get; set; }
    public string? AuthorizationCode { get; set; }
    public string? ErrorMessage { get; set; }
    public int StatusCode { get; set; }
}

