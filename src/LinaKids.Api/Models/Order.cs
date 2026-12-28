namespace LinaKids.Api.Models;

public enum OrderStatus
{
    PendingReview = 0,
    PaymentApproved = 1,
    PaymentRejected = 2,
    Processing = 3,
    Shipped = 4,
    Completed = 5
}

public sealed class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OrderNumber { get; set; } = "";
    public string TrackingTokenHash { get; set; } = "";
    public string CustomerFirstName { get; set; } = "";
    public string CustomerLastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public long ClaimedAmountRial { get; set; }
    public string ProductImagePath { get; set; } = "";
    public string PaymentReceiptPath { get; set; } = "";
    public OrderStatus Status { get; set; } = OrderStatus.PendingReview;
    public string? SellerMessage { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAt { get; set; }
}
