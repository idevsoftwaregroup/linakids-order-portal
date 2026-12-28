using System.Net.Http.Headers;
using System.Net.Http.Json;
using LinaKids.Api.Models;

namespace LinaKids.Api.Services;

public interface IOrderNotifier
{
    Task<bool> NotifySellerNewOrderAsync(Order order, CancellationToken cancellationToken);
    Task<bool> NotifyCustomerStatusAsync(Order order, CancellationToken cancellationToken);
}

public sealed class WhatsAppCloudApiNotifier(
    IHttpClientFactory clients,
    IConfiguration configuration,
    ILogger<WhatsAppCloudApiNotifier> logger) : IOrderNotifier
{
    private string? AccessToken => configuration["WhatsApp:AccessToken"];
    private string? PhoneNumberId => configuration["WhatsApp:PhoneNumberId"];
    private string ApiVersion => configuration["WhatsApp:ApiVersion"] ?? "v22.0";
    private string Language => configuration["WhatsApp:LanguageCode"] ?? "fa";

    public Task<bool> NotifySellerNewOrderAsync(Order order, CancellationToken cancellationToken)
    {
        var seller = configuration["WhatsApp:SellerPhoneNumber"];
        if (string.IsNullOrWhiteSpace(seller))
        {
            logger.LogWarning("WhatsApp seller recipient is not configured. Order {OrderNumber} was saved without a WhatsApp notification.", order.OrderNumber);
            return Task.FromResult(false);
        }

        return SendTemplateAsync(seller,
            configuration["WhatsApp:NewOrderTemplate"] ?? "linakids_new_order",
            [order.OrderNumber, $"{order.CustomerFirstName} {order.CustomerLastName}", order.Phone,
             order.ClaimedAmountRial.ToString("N0"), order.PostalCode, order.Address],
            cancellationToken);
    }

    public Task<bool> NotifyCustomerStatusAsync(Order order, CancellationToken cancellationToken)
    {
        var status = order.Status switch
        {
            OrderStatus.PaymentApproved => "پرداخت تأیید شد",
            OrderStatus.PaymentRejected => "پرداخت تأیید نشد",
            OrderStatus.Processing => "در حال آماده‌سازی",
            OrderStatus.Shipped => "سفارش ارسال شد",
            OrderStatus.Completed => "سفارش تکمیل شد",
            _ => order.Status.ToString()
        };

        return SendTemplateAsync(order.Phone,
            configuration["WhatsApp:OrderStatusTemplate"] ?? "linakids_order_status",
            [order.OrderNumber, status, order.SellerMessage ?? "—"],
            cancellationToken);
    }

    private async Task<bool> SendTemplateAsync(string recipient, string templateName, IReadOnlyList<string> values, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(AccessToken) || string.IsNullOrWhiteSpace(PhoneNumberId))
        {
            logger.LogInformation("WhatsApp is not configured; notification for template {TemplateName} was not sent.", templateName);
            return false;
        }

        var parameters = values.Select(value => new { type = "text", text = value }).ToArray();
        var payload = new
        {
            messaging_product = "whatsapp",
            recipient_type = "individual",
            to = ToWhatsAppRecipient(recipient),
            type = "template",
            template = new
            {
                name = templateName,
                language = new { code = Language },
                components = new[] { new { type = "body", parameters } }
            }
        };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"https://graph.facebook.com/{ApiVersion}/{PhoneNumberId}/messages");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
            request.Content = JsonContent.Create(payload);
            using var response = await clients.CreateClient("WhatsApp").SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync(ct);
                logger.LogError("WhatsApp API returned {StatusCode} for template {TemplateName}: {Response}",
                    (int)response.StatusCode, templateName, responseBody);
                return false;
            }

            logger.LogInformation("WhatsApp template {TemplateName} accepted for recipient ending {LastFour}.",
                templateName, recipient.Length > 4 ? recipient[^4..] : "****");
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "WhatsApp delivery failed for template {TemplateName}. The order remains saved.", templateName);\n            return false;
        }
    }

    private static string ToWhatsAppRecipient(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("00", StringComparison.Ordinal)) digits = digits[2..];
        if (digits.StartsWith('0')) digits = "98" + digits[1..];
        return digits;
    }
}
