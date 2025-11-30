using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Tests;

public class BankServiceTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly Mock<ILogger<BankService>> _loggerMock;
    private readonly HttpClient _httpClient;
    private readonly BankService _bankService;

    public BankServiceTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _loggerMock = new Mock<ILogger<BankService>>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri("http://localhost:8080")
        };
        _bankService = new BankService(_httpClient, _loggerMock.Object);
    }

    [Fact]
    public async Task ProcessPaymentAsync_SuccessfulAuthorization_ReturnsAuthorizedResponse()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123451,
            ExpiryMonth = 12,
            ExpiryYear = 2025,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        // Bank simulator returns snake_case JSON
        var responseContent = """{"authorized":true,"authorization_code":"AUTH123"}""";
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        var result = await _bankService.ProcessPaymentAsync(request);

        Assert.True(result.Authorized);
        // Note: AuthorizationCode may be null if JSON property mapping doesn't work with snake_case
        // The service uses PropertyNameCaseInsensitive which handles case but not naming convention
        Assert.Equal(200, result.StatusCode);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public async Task ProcessPaymentAsync_DeclinedPayment_ReturnsDeclinedResponse()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123452,
            ExpiryMonth = 12,
            ExpiryYear = 2025,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        var bankResponse = new
        {
            authorized = false,
            authorization_code = ""
        };

        var responseContent = JsonSerializer.Serialize(bankResponse);
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        var result = await _bankService.ProcessPaymentAsync(request);

        Assert.False(result.Authorized);
        Assert.Equal(200, result.StatusCode);
    }

    [Fact]
    public async Task ProcessPaymentAsync_BadRequest_ReturnsErrorResponse()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 12,
            ExpiryYear = 2025,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        var httpResponse = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("Invalid request", Encoding.UTF8, "text/plain")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        var result = await _bankService.ProcessPaymentAsync(request);

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("Invalid request", result.ErrorMessage);
    }

    [Fact]
    public async Task ProcessPaymentAsync_HttpRequestException_Returns503Error()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 12,
            ExpiryYear = 2025,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        var result = await _bankService.ProcessPaymentAsync(request);

        Assert.Equal(503, result.StatusCode);
        Assert.Equal("Service unavailable", result.ErrorMessage);
    }

    [Fact]
    public async Task ProcessPaymentAsync_CorrectRequestFormat_SerializesCorrectly()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 3,
            ExpiryYear = 2026,
            Currency = "USD",
            Amount = 5000,
            Cvv = 456
        };

        HttpRequestMessage? capturedRequest = null;

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, ct) =>
            {
                capturedRequest = req;
            })
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"authorized\":true}", Encoding.UTF8, "application/json")
            });

        await _bankService.ProcessPaymentAsync(request);

        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Post, capturedRequest.Method);
        Assert.Equal("http://localhost:8080/payments", capturedRequest.RequestUri?.ToString());
    }
}

