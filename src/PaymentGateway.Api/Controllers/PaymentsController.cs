using Microsoft.AspNetCore.Mvc;
using PaymentGateway.Api.Enums;
using PaymentGateway.Api.Models;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PaymentsController : ControllerBase
{
    private readonly PaymentsRepository _paymentsRepository;
    private readonly IPaymentValidationService _validationService;
    private readonly IBankService _bankService;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        PaymentsRepository paymentsRepository,
        IPaymentValidationService validationService,
        IBankService bankService,
        ILogger<PaymentsController> logger)
    {
        _paymentsRepository = paymentsRepository;
        _validationService = validationService;
        _bankService = bankService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<PostPaymentResponse>> ProcessPaymentAsync(
        [FromBody] PostPaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKeyHeader)
    {
        var paymentId = Guid.Parse(idempotencyKeyHeader);
        
        // Check if payment with this ID already exists
        var existingPayment = _paymentsRepository.Get(paymentId);
        if (existingPayment != null)
        {
            _logger.LogInformation("Payment request with idempotency key {IdempotencyKey} already exists. Returning existing payment {PaymentId}", 
                idempotencyKeyHeader, existingPayment.Id);
            return Ok(existingPayment);
        }

        // Validate the request
        var validationResult = _validationService.Validate(request);
        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Payment request validation failed: {Errors}", string.Join(", ", validationResult.Errors));
            return BadRequest(ErrorActivity.ValidationError(validationResult.Errors));
        }

        // Extract last 4 digits of card number
        var cardNumberString = request.CardNumber.ToString();
        var cardNumberLastFour = int.Parse(cardNumberString.Substring(cardNumberString.Length - 4));

        // Call bank simulator
        var bankResponse = await _bankService.ProcessPaymentAsync(request);

        PaymentStatus status;
        if (bankResponse.StatusCode == 400)
        {
            // Bank rejected due to invalid data - this shouldn't happen if validation is correct
            status = PaymentStatus.Rejected;
        }
        else if (bankResponse.StatusCode == 503)
        {
            // Service unavailable - treat as rejected
            status = PaymentStatus.Rejected;
        }
        else if (bankResponse.Authorized)
        {
            status = PaymentStatus.Authorized;
        }
        else
        {
            status = PaymentStatus.Declined;
        }

        // Create payment response
        var paymentResponse = new PostPaymentResponse
        {
            Id = paymentId,
            Status = status,
            CardNumberLastFour = cardNumberLastFour,
            ExpiryMonth = request.ExpiryMonth,
            ExpiryYear = request.ExpiryYear,
            Currency = request.Currency,
            Amount = request.Amount
        };

        // Only store payments that were sent to the bank (Authorized or Declined)
        if (status == PaymentStatus.Authorized || status == PaymentStatus.Declined)
        {
            _paymentsRepository.Add(paymentResponse);
        }

        // Return appropriate status code
        if (status == PaymentStatus.Rejected)
        {
            // Return payment response with Rejected status for consistency
            // The error details are logged but the payment response is returned
            return BadRequest(paymentResponse);
        }

        return Ok(paymentResponse);
    }

    [HttpGet("{id:guid}")]
    public ActionResult<GetPaymentResponse> GetPaymentAsync(Guid id)
    {
        var payment = _paymentsRepository.Get(id);

        if (payment == null)
        {
            return NotFound(ErrorActivity.NotFoundError(id));
        }

        var response = new GetPaymentResponse
        {
            Id = payment.Id,
            Status = payment.Status,
            CardNumberLastFour = payment.CardNumberLastFour,
            ExpiryMonth = payment.ExpiryMonth,
            ExpiryYear = payment.ExpiryYear,
            Currency = payment.Currency,
            Amount = payment.Amount
        };

        return Ok(response);
    }
}