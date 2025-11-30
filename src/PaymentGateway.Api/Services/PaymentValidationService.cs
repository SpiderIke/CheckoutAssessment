using PaymentGateway.Api.Models.Requests;

namespace PaymentGateway.Api.Services;

public class PaymentValidationService : IPaymentValidationService
{
    private static readonly HashSet<string> SupportedCurrencies = new(StringComparer.OrdinalIgnoreCase)
    {
        "GBP", "USD", "EUR"
    };

    public ValidationResult Validate(PostPaymentRequest request)
    {
        var result = new ValidationResult { IsValid = true };

        // Card number validation - convert to string for length check
        var cardNumberString = request.CardNumber.ToString();
        if (request.CardNumber <= 0)
        {
            result.Errors.Add("Card number is required");
            result.IsValid = false;
        }
        else
        {
            if (cardNumberString.Length < 14 || cardNumberString.Length > 19)
            {
                result.Errors.Add("Card number must be between 14-19 characters long");
                result.IsValid = false;
            }

            if (!cardNumberString.All(char.IsDigit))
            {
                result.Errors.Add("Card number must only contain numeric characters");
                result.IsValid = false;
            }
        }

        // Expiry month validation
        if (request.ExpiryMonth < 1 || request.ExpiryMonth > 12)
        {
            result.Errors.Add("Expiry month must be between 1-12");
            result.IsValid = false;
        }

        // Expiry year validation
        var currentYear = DateTime.UtcNow.Year;
        var currentMonth = DateTime.UtcNow.Month;

        if (request.ExpiryYear < currentYear)
        {
            result.Errors.Add("Expiry year must be in the future");
            result.IsValid = false;
        }
        else if (request.ExpiryYear == currentYear && request.ExpiryMonth < currentMonth)
        {
            result.Errors.Add("Expiry date must be in the future");
            result.IsValid = false;
        }

        // Currency validation
        if (string.IsNullOrWhiteSpace(request.Currency))
        {
            result.Errors.Add("Currency is required");
            result.IsValid = false;
        }
        else
        {
            if (request.Currency.Length != 3)
            {
                result.Errors.Add("Currency must be 3 characters");
                result.IsValid = false;
            }

            if (!SupportedCurrencies.Contains(request.Currency))
            {
                result.Errors.Add($"Currency '{request.Currency}' is not supported. Supported currencies: {string.Join(", ", SupportedCurrencies)}");
                result.IsValid = false;
            }
        }

        // Amount validation
        if (request.Amount <= 0)
        {
            result.Errors.Add("Amount must be a positive integer");
            result.IsValid = false;
        }

        // CVV validation - convert to string for length check
        if (request.Cvv <= 0)
        {
            result.Errors.Add("CVV is required");
            result.IsValid = false;
        }
        else
        {
            var cvvString = request.Cvv.ToString();
            if (cvvString.Length < 3 || cvvString.Length > 4)
            {
                result.Errors.Add("CVV must be 3-4 characters long");
                result.IsValid = false;
            }
        }

        return result;
    }
}

