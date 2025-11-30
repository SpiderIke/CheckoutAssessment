using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Tests;

public class PaymentValidationServiceTests
{
    private readonly PaymentValidationService _validationService;

    public PaymentValidationServiceTests()
    {
        _validationService = new PaymentValidationService();
    }

    [Fact]
    public void Validate_ValidRequest_ReturnsValid()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        var result = _validationService.Validate(request);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_MissingCardNumber_ReturnsInvalid()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 0,
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        var result = _validationService.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains("Card number is required", result.Errors);
    }

    [Fact]
    public void Validate_CardNumberTooShort_ReturnsInvalid()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123, // 13 digits
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        var result = _validationService.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains("Card number must be between 14-19 characters long", result.Errors);
    }

    [Fact]
    public void Validate_InvalidExpiryMonth_ReturnsInvalid()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 13,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        var result = _validationService.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains("Expiry month must be between 1-12", result.Errors);
    }

    [Fact]
    public void Validate_ExpiredCard_ReturnsInvalid()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 1,
            ExpiryYear = DateTime.UtcNow.Year - 1,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        var result = _validationService.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains("Expiry year must be in the future", result.Errors);
    }

    [Fact]
    public void Validate_ExpiredCardThisMonth_ReturnsInvalid()
    {
        var currentDate = DateTime.UtcNow;
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = currentDate.Month - 1,
            ExpiryYear = currentDate.Year,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 123
        };

        var result = _validationService.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains("Expiry date must be in the future", result.Errors);
    }

    [Fact]
    public void Validate_InvalidCurrency_ReturnsInvalid()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Currency = "XXX",
            Amount = 1000,
            Cvv = 123
        };

        var result = _validationService.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("Currency 'XXX' is not supported"));
    }

    [Fact]
    public void Validate_InvalidCvvLength_ReturnsInvalid()
    {
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 1000,
            Cvv = 12 
        };

        var result = _validationService.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains("CVV must be 3-4 characters long", result.Errors);
    }

    [Fact]
    public void Validate_ZeroAmount_ReturnsInvalid()
    {    
        var request = new PostPaymentRequest
        {
            CardNumber = 1234567890123456,
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Currency = "GBP",
            Amount = 0,
            Cvv = 123
        };
      
        var result = _validationService.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains("Amount must be a positive integer", result.Errors);
    }
}

