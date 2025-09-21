// PR: Extract duplicate payment processing logic into shared service
// Refactoring: Consolidate scattered payment logic into a centralized service

using Microsoft.Extensions.Logging;

namespace InterviewPR.Refactoring;

// BEFORE: Duplicate payment logic scattered across multiple classes

public class OrderService_Before
{
    public async Task ProcessOrderPayment(Order order, PaymentInfo paymentInfo)
    {
        // Duplicate validation logic
        if (paymentInfo.Amount <= 0)
            throw new ArgumentException("Invalid payment amount");
        
        if (string.IsNullOrEmpty(paymentInfo.CardNumber))
            throw new ArgumentException("Card number required");

        // Duplicate payment gateway call
        var gateway = new PaymentGateway();
        var result = await gateway.ChargeAsync(paymentInfo.CardNumber, paymentInfo.Amount);
        
        if (!result.Success)
            throw new PaymentException(result.ErrorMessage);

        // Duplicate logging
        Console.WriteLine($"Payment processed for order {order.Id}: ${paymentInfo.Amount}");
        
        order.Status = OrderStatus.Paid;
    }
}

public class SubscriptionService_Before
{
    public async Task ProcessSubscriptionPayment(Subscription subscription, PaymentInfo paymentInfo)
    {
        // Same validation logic duplicated
        if (paymentInfo.Amount <= 0)
            throw new ArgumentException("Invalid payment amount");
        
        if (string.IsNullOrEmpty(paymentInfo.CardNumber))
            throw new ArgumentException("Card number required");

        // Same payment gateway call duplicated
        var gateway = new PaymentGateway();
        var result = await gateway.ChargeAsync(paymentInfo.CardNumber, paymentInfo.Amount);
        
        if (!result.Success)
            throw new PaymentException(result.ErrorMessage);

        // Same logging duplicated
        Console.WriteLine($"Payment processed for subscription {subscription.Id}: ${paymentInfo.Amount}");
        
        subscription.NextBillingDate = DateTime.Now.AddMonths(1);
    }
}

// AFTER: Refactored with centralized payment service

public interface IPaymentProcessingService
{
    Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request);
}

public class PaymentProcessingService : IPaymentProcessingService
{
    private readonly IPaymentGateway _paymentGateway;
    private readonly ILogger<PaymentProcessingService> _logger;
    private readonly IPaymentValidator _validator;

    public PaymentProcessingService(
        IPaymentGateway paymentGateway,
        ILogger<PaymentProcessingService> logger,
        IPaymentValidator validator)
    {
        _paymentGateway = paymentGateway;
        _logger = logger;
        _validator = validator;
    }

    public async Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request)
    {
        try
        {
            // Centralized validation
            var validationResult = _validator.Validate(request);
            if (!validationResult.IsValid)
            {
                _logger.LogWarning("Payment validation failed: {Errors}", string.Join(", ", validationResult.Errors));
                return PaymentResult.Failure(string.Join(", ", validationResult.Errors));
            }

            // Centralized payment processing
            _logger.LogInformation("Processing payment of {Amount} for {PaymentType} {EntityId}", 
                request.Amount, request.PaymentType, request.EntityId);

            var gatewayResult = await _paymentGateway.ChargeAsync(request.PaymentInfo.CardNumber, request.Amount);
            
            if (!gatewayResult.Success)
            {
                _logger.LogError("Payment gateway failed: {Error}", gatewayResult.ErrorMessage);
                return PaymentResult.Failure(gatewayResult.ErrorMessage);
            }

            // Centralized success logging
            _logger.LogInformation("Payment processed successfully for {PaymentType} {EntityId}: ${Amount}", 
                request.PaymentType, request.EntityId, request.Amount);

            return PaymentResult.Success(gatewayResult.TransactionId, gatewayResult.ProcessedAmount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error processing payment for {PaymentType} {EntityId}", 
                request.PaymentType, request.EntityId);
            return PaymentResult.Failure("Payment processing failed due to system error");
        }
    }
}

// Supporting classes for the refactored solution
public class PaymentValidator : IPaymentValidator
{
    public ValidationResult Validate(PaymentRequest request)
    {
        var errors = new List<string>();

        if (request.Amount <= 0)
            errors.Add("Payment amount must be greater than zero");

        if (string.IsNullOrWhiteSpace(request.PaymentInfo?.CardNumber))
            errors.Add("Card number is required");

        if (request.PaymentInfo?.CardNumber?.Length < 13 || request.PaymentInfo?.CardNumber?.Length > 19)
            errors.Add("Card number must be between 13 and 19 digits");

        if (string.IsNullOrWhiteSpace(request.EntityId))
            errors.Add("Entity ID is required");

        return new ValidationResult(errors.Count == 0, errors);
    }
}

// Refactored services using the centralized payment service
public class OrderService_After
{
    private readonly IPaymentProcessingService _paymentService;

    public OrderService_After(IPaymentProcessingService paymentService)
    {
        _paymentService = paymentService;
    }

    public async Task ProcessOrderPayment(Order order, PaymentInfo paymentInfo)
    {
        var request = new PaymentRequest
        {
            EntityId = order.Id.ToString(),
            PaymentType = "Order",
            Amount = paymentInfo.Amount,
            PaymentInfo = paymentInfo
        };

        var result = await _paymentService.ProcessPaymentAsync(request);
        
        if (!result.IsSuccess)
            throw new PaymentException(result.ErrorMessage);

        order.Status = OrderStatus.Paid;
        order.TransactionId = result.TransactionId;
    }
}

public class SubscriptionService_After
{
    private readonly IPaymentProcessingService _paymentService;

    public SubscriptionService_After(IPaymentProcessingService paymentService)
    {
        _paymentService = paymentService;
    }

    public async Task ProcessSubscriptionPayment(Subscription subscription, PaymentInfo paymentInfo)
    {
        var request = new PaymentRequest
        {
            EntityId = subscription.Id.ToString(),
            PaymentType = "Subscription",
            Amount = paymentInfo.Amount,
            PaymentInfo = paymentInfo
        };

        var result = await _paymentService.ProcessPaymentAsync(request);
        
        if (!result.IsSuccess)
            throw new PaymentException(result.ErrorMessage);

        subscription.NextBillingDate = DateTime.Now.AddMonths(1);
        subscription.LastTransactionId = result.TransactionId;
    }
}

// Supporting models and interfaces
public class PaymentRequest
{
    public string EntityId { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentInfo PaymentInfo { get; set; } = new();
}

public class PaymentResult
{
    public bool IsSuccess { get; init; }
    public string? ErrorMessage { get; init; }
    public string? TransactionId { get; init; }
    public decimal ProcessedAmount { get; init; }

    public static PaymentResult Success(string transactionId, decimal amount) =>
        new() { IsSuccess = true, TransactionId = transactionId, ProcessedAmount = amount };

    public static PaymentResult Failure(string error) =>
        new() { IsSuccess = false, ErrorMessage = error };
}

public interface IPaymentValidator
{
    ValidationResult Validate(PaymentRequest request);
}

public class ValidationResult
{
    public bool IsValid { get; init; }
    public List<string> Errors { get; init; } = new();

    public ValidationResult(bool isValid, List<string> errors)
    {
        IsValid = isValid;
        Errors = errors;
    }
}

public interface IPaymentGateway
{
    Task<GatewayResult> ChargeAsync(string cardNumber, decimal amount);
}

public class PaymentGateway : IPaymentGateway
{
    public async Task<GatewayResult> ChargeAsync(string cardNumber, decimal amount)
    {
        // Simulate payment gateway call
        await Task.Delay(100);
        return new GatewayResult { Success = true, TransactionId = Guid.NewGuid().ToString(), ProcessedAmount = amount };
    }
}

public class GatewayResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? TransactionId { get; set; }
    public decimal ProcessedAmount { get; set; }
}

// Models
public class Order
{
    public int Id { get; set; }
    public OrderStatus Status { get; set; }
    public string? TransactionId { get; set; }
}

public class Subscription
{
    public int Id { get; set; }
    public DateTime NextBillingDate { get; set; }
    public string? LastTransactionId { get; set; }
}

public class PaymentInfo
{
    public decimal Amount { get; set; }
    public string CardNumber { get; set; } = string.Empty;
}

public enum OrderStatus { Pending, Paid, Cancelled }

public class PaymentException : Exception
{
    public PaymentException(string message) : base(message) { }
}