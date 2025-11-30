using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PaymentGateway.Api.Models.Requests;

namespace PaymentGateway.Api.Services;

public class BankService : IBankService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BankService> _logger;
    private const string BankSimulatorUrl = "http://localhost:8080/payments";

    public BankService(HttpClient httpClient, ILogger<BankService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<BankResponse> ProcessPaymentAsync(PostPaymentRequest request)
    {
        try
        {
            var bankRequest = new
            {
                card_number = request.CardNumber.ToString(),
                expiry_date = $"{request.ExpiryMonth:D2}/{request.ExpiryYear}",
                currency = request.Currency,
                amount = request.Amount,
                cvv = request.Cvv.ToString()
            };

            var response = await _httpClient.PostAsJsonAsync(BankSimulatorUrl, bankRequest);
            var content = await response.Content.ReadAsStringAsync();

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var bankResult = JsonSerializer.Deserialize<BankResponse>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return new BankResponse
                {
                    Authorized = bankResult?.Authorized ?? false,
                    AuthorizationCode = bankResult?.AuthorizationCode,
                    StatusCode = (int)response.StatusCode
                };
            }

            return new BankResponse
            {
                StatusCode = (int)response.StatusCode,
                ErrorMessage = content
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error calling bank simulator");
            return new BankResponse
            {
                StatusCode = 503,
                ErrorMessage = "Service unavailable"
            };
        }
    }
}

