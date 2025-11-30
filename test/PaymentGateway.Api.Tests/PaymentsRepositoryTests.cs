using PaymentGateway.Api.Models;
using PaymentGateway.Api.Models.Responses;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Tests;

public class PaymentsRepositoryTests
{
    [Fact]
    public void Add_ValidPayment_AddsToRepository()
    {
        var repository = new PaymentsRepository();
        var payment = new PostPaymentResponse
        {
            Id = Guid.NewGuid(),
            Status = PaymentStatus.Authorized,
            CardNumberLastFour = 1234,
            ExpiryMonth = 12,
            ExpiryYear = 2025,
            Currency = "GBP",
            Amount = 1000
        };

        repository.Add(payment);

        Assert.Single(repository.Payments);
        Assert.Equal(payment.Id, repository.Payments[0].Id);
    }

    [Fact]
    public void Get_ExistingPaymentId_ReturnsPayment()
    {
        var repository = new PaymentsRepository();
        var paymentId = Guid.NewGuid();
        var payment = new PostPaymentResponse
        {
            Id = paymentId,
            Status = PaymentStatus.Authorized,
            CardNumberLastFour = 1234,
            ExpiryMonth = 12,
            ExpiryYear = 2025,
            Currency = "GBP",
            Amount = 1000
        };
        repository.Add(payment);

        var result = repository.Get(paymentId);

        Assert.NotNull(result);
        Assert.Equal(paymentId, result.Id);
        Assert.Equal(PaymentStatus.Authorized, result.Status);
    }

    [Fact]
    public void Get_NonExistentPaymentId_ReturnsNull()
    {
        var repository = new PaymentsRepository();
        var existingPayment = new PostPaymentResponse
        {
            Id = Guid.NewGuid(),
            Status = PaymentStatus.Authorized,
            CardNumberLastFour = 1234,
            ExpiryMonth = 12,
            ExpiryYear = 2025,
            Currency = "GBP",
            Amount = 1000
        };
        repository.Add(existingPayment);

        var result = repository.Get(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public void Add_MultiplePayments_AllAreStored()
    {
        var repository = new PaymentsRepository();
        var payment1 = new PostPaymentResponse
        {
            Id = Guid.NewGuid(),
            Status = PaymentStatus.Authorized,
            CardNumberLastFour = 1234,
            ExpiryMonth = 12,
            ExpiryYear = 2025,
            Currency = "GBP",
            Amount = 1000
        };
        var payment2 = new PostPaymentResponse
        {
            Id = Guid.NewGuid(),
            Status = PaymentStatus.Declined,
            CardNumberLastFour = 5678,
            ExpiryMonth = 6,
            ExpiryYear = 2026,
            Currency = "USD",
            Amount = 2000
        };

        repository.Add(payment1);
        repository.Add(payment2);

        Assert.Equal(2, repository.Payments.Count);
        Assert.Contains(repository.Payments, p => p.Id == payment1.Id);
        Assert.Contains(repository.Payments, p => p.Id == payment2.Id);
    }
}

