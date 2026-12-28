namespace LinaKids.Api.Models;

public sealed class WhatsAppDeliveryStatus
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ProviderMessageId { get; set; } = "";
    public string Status { get; set; } = "";
    public string? RecipientLastFour { get; set; }
    public DateTimeOffset? ProviderTimestamp { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorTitle { get; set; }
    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;
}
