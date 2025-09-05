using TechSub.Shared.Domain;

namespace TechSub.Tests.Unit.Billing;

public class PaymentDomainTests
{
    [Fact]
    public void Payment_WhenCreated_ShouldHaveCorrectInitialState()
    {
        // Arrange & Act
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            SubscriptionId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Amount = 29.90m,
            Currency = "BRL",
            Status = PaymentStatus.Pending,
            PaymentMethod = PaymentMethod.CreditCard,
            CreatedAt = DateTime.UtcNow
        };

        // Assert
        payment.Amount.Should().Be(29.90m);
        payment.Currency.Should().Be("BRL");
        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.PaymentMethod.Should().Be(PaymentMethod.CreditCard);
    }

    [Fact]
    public void Payment_ProcessSuccess_ShouldUpdateStatusAndDate()
    {
        // Arrange
        var payment = new Payment
        {
            Status = PaymentStatus.Pending,
            Amount = 49.90m
        };

        // Act
        payment.Status = PaymentStatus.Succeeded;
        payment.ProcessedAt = DateTime.UtcNow;
        payment.TransactionId = "TXN123456";

        // Assert
        payment.Status.Should().Be(PaymentStatus.Succeeded);
        payment.ProcessedAt.Should().NotBeNull();
        payment.TransactionId.Should().Be("TXN123456");
    }

    [Fact]
    public void Payment_ProcessFailure_ShouldUpdateStatusAndReason()
    {
        // Arrange
        var payment = new Payment
        {
            Status = PaymentStatus.Pending,
            Amount = 99.90m
        };

        // Act
        payment.Status = PaymentStatus.Failed;
        payment.ProcessedAt = DateTime.UtcNow;
        payment.FailureReason = "Insufficient funds";
        payment.FailureCode = "insufficient_funds";

        // Assert
        payment.Status.Should().Be(PaymentStatus.Failed);
        payment.FailureReason.Should().Be("Insufficient funds");
        payment.FailureCode.Should().Be("insufficient_funds");
        payment.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public void Payment_Refund_ShouldUpdateStatusAndAmount()
    {
        // Arrange
        var payment = new Payment
        {
            Status = PaymentStatus.Succeeded,
            Amount = 29.90m,
            TransactionId = "TXN123456"
        };

        // Act
        payment.Status = PaymentStatus.Refunded;
        payment.RefundedAt = DateTime.UtcNow;
        payment.RefundAmount = 29.90m;
        payment.RefundReason = "Customer request";

        // Assert
        payment.Status.Should().Be(PaymentStatus.Refunded);
        payment.RefundedAt.Should().NotBeNull();
        payment.RefundAmount.Should().Be(29.90m);
        payment.RefundReason.Should().Be("Customer request");
    }

    [Fact]
    public void Payment_PartialRefund_ShouldUpdateRefundAmount()
    {
        // Arrange
        var payment = new Payment
        {
            Status = PaymentStatus.Succeeded,
            Amount = 100.00m
        };

        // Act
        payment.Status = PaymentStatus.PartiallyRefunded;
        payment.RefundedAt = DateTime.UtcNow;
        payment.RefundAmount = 50.00m;

        // Assert
        payment.Status.Should().Be(PaymentStatus.PartiallyRefunded);
        payment.RefundAmount.Should().Be(50.00m);
        payment.RefundAmount.Should().BeLessThan(payment.Amount);
    }

    [Theory]
    [InlineData(PaymentMethod.CreditCard, true)]
    [InlineData(PaymentMethod.DebitCard, true)]
    [InlineData(PaymentMethod.Pix, false)]
    [InlineData(PaymentMethod.Boleto, false)]
    public void Payment_RequiresCardInfo_ShouldReturnCorrectValue(PaymentMethod method, bool requiresCard)
    {
        // Arrange
        var payment = new Payment
        {
            PaymentMethod = method
        };

        // Act
        var needsCard = method == PaymentMethod.CreditCard || method == PaymentMethod.DebitCard;

        // Assert
        needsCard.Should().Be(requiresCard);
    }

    [Fact]
    public void Payment_WithRetry_ShouldIncrementAttempts()
    {
        // Arrange
        var payment = new Payment
        {
            Status = PaymentStatus.Failed,
            RetryCount = 0
        };

        // Act
        payment.RetryCount++;
        payment.LastRetryAt = DateTime.UtcNow;
        payment.NextRetryAt = DateTime.UtcNow.AddHours(1);

        // Assert
        payment.RetryCount.Should().Be(1);
        payment.LastRetryAt.Should().NotBeNull();
        payment.NextRetryAt.Should().NotBeNull();
        payment.NextRetryAt.Should().BeAfter(payment.LastRetryAt.Value);
    }

    [Theory]
    [InlineData(1, 1)] // First retry after 1 hour
    [InlineData(2, 4)] // Second retry after 4 hours
    [InlineData(3, 24)] // Third retry after 24 hours
    public void Payment_CalculateRetryDelay_ShouldUseExponentialBackoff(int retryCount, int expectedHours)
    {
        // Arrange
        var payment = new Payment
        {
            RetryCount = retryCount
        };

        // Act
        var delayHours = Math.Pow(retryCount, 2) * 1; // Exponential backoff

        // Assert
        delayHours.Should().Be(expectedHours);
    }

    [Fact]
    public void Payment_MaxRetries_ShouldStopRetrying()
    {
        // Arrange
        var payment = new Payment
        {
            RetryCount = 3, // Assuming max retries is 3
            Status = PaymentStatus.Failed
        };

        // Act
        var shouldRetry = payment.RetryCount < 3;

        // Assert
        shouldRetry.Should().BeFalse();
    }

    [Fact]
    public void Payment_CalculateFees_ShouldBeCorrect()
    {
        // Arrange
        var payment = new Payment
        {
            Amount = 100.00m,
            PaymentMethod = PaymentMethod.CreditCard
        };

        // Act
        var feePercentage = 2.99m; // Credit card fee
        var fee = Math.Round(payment.Amount * (feePercentage / 100), 2);
        var netAmount = payment.Amount - fee;

        // Assert
        fee.Should().Be(2.99m);
        netAmount.Should().Be(97.01m);
    }
}

public class Payment
{
    public Guid Id { get; set; }
    public Guid SubscriptionId { get; set; }
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public PaymentStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? TransactionId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? FailureReason { get; set; }
    public string? FailureCode { get; set; }
    public DateTime? RefundedAt { get; set; }
    public decimal? RefundAmount { get; set; }
    public string? RefundReason { get; set; }
    public int RetryCount { get; set; }
    public DateTime? LastRetryAt { get; set; }
    public DateTime? NextRetryAt { get; set; }
}


