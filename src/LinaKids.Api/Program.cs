using System.Security.Cryptography;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Text;
using System.Threading.RateLimiting;
using System.Text.RegularExpressions;
using LinaKids.Api.Data;
using LinaKids.Api.Models;
using LinaKids.Api.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("ConnectionStrings:Database must be configured.");

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 17 * 1024 * 1024;
    options.ValueLengthLimit = 16 * 1024;
    options.MultipartHeadersLengthLimit = 16 * 1024;
});
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
var privateDataRoot = Path.Combine(builder.Environment.ContentRootPath, "private");
var dataProtectionPath = builder.Configuration["Storage:DataProtectionPath"] ?? Path.Combine(privateDataRoot, "data-protection-keys");
Directory.CreateDirectory(dataProtectionPath);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath)).SetApplicationName("LinaKids");
builder.Services.AddScoped<ICustomerPushNotifier, WebPushCustomerNotifier>();
builder.Services.AddSingleton<PrivateFileStorage>();
builder.Services.AddHttpClient("WhatsApp", client => client.Timeout = TimeSpan.FromSeconds(12));
builder.Services.AddSingleton<IOrderNotifier, WhatsAppCloudApiNotifier>();
builder.Services.AddHostedService<NotificationOutboxWorker>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:3000"];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = builder.Environment.IsDevelopment() ? ".LinaKids.Admin" : "__Host-LinaKids.Admin";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.Path = "/";
    options.Cookie.IsEssential = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("order-submit", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("admin-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

// Optional one-time schema initialization for hosts without server-side CLI access.
// Set Database__MigrateOnStartup=true for the first deployment, then disable it after verification.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}
app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("Referrer-Policy", "no-referrer");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    await next();
});
if (!app.Environment.IsDevelopment()) app.UseHsts();

// Serve the statically exported Next.js UI from the same IIS website.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();
app.Use(async (context, next) =>
{
    var isAdminMutation = context.Request.Path.StartsWithSegments("/api/admin") &&
        !HttpMethods.IsGet(context.Request.Method) &&
        !HttpMethods.IsHead(context.Request.Method) &&
        !HttpMethods.IsOptions(context.Request.Method);
    var isLogin = context.Request.Path == "/api/admin/session/login";
    if (isAdminMutation && !isLogin)
    {
        var origin = context.Request.Headers["Origin"].ToString().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(origin) || !allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "Untrusted request origin." });
            return;
        }
    }

    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "LinaKids.Api" }));

app.MapGet("/api/webhooks/whatsapp", (HttpRequest request, IConfiguration config) =>
{
    var mode = request.Query["hub.mode"].ToString();
    var suppliedToken = request.Query["hub.verify_token"].ToString();
    var challenge = request.Query["hub.challenge"].ToString();
    var expectedToken = config["Meta:WebhookVerifyToken"];
    if (mode != "subscribe" || string.IsNullOrWhiteSpace(expectedToken) ||
        string.IsNullOrWhiteSpace(suppliedToken) ||
        !CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedToken), Encoding.UTF8.GetBytes(suppliedToken)))
        return Results.Unauthorized();

    return Results.Text(challenge, "text/plain");
});

app.MapPost("/api/webhooks/whatsapp", async (
    HttpContext http,
    IConfiguration config,
    ILoggerFactory loggerFactory,
    AppDbContext db,
    CancellationToken ct) =>
{
    const long maxPayloadBytes = 1_048_576;
    var appSecret = config["Meta:AppSecret"];
    if (string.IsNullOrWhiteSpace(appSecret))
        return Results.Problem("WhatsApp webhook is not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);

    var sizeFeature = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
    if (sizeFeature is { IsReadOnly: false }) sizeFeature.MaxRequestBodySize = maxPayloadBytes;
    if (http.Request.ContentLength is > maxPayloadBytes)
        return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

    await using var buffer = new MemoryStream();
    await http.Request.Body.CopyToAsync(buffer, ct);
    if (buffer.Length > maxPayloadBytes)
        return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

    var payload = buffer.ToArray();
    var signature = http.Request.Headers["X-Hub-Signature-256"].ToString();
    if (!MetaWebhookSignatureValidator.IsValid(payload, signature, appSecret))
        return Results.Unauthorized();

    try
    {
        using var document = System.Text.Json.JsonDocument.Parse(payload);
        var logger = loggerFactory.CreateLogger("LinaKids.WhatsAppWebhook");
        var statusCount = 0;
        if (document.RootElement.TryGetProperty("entry", out var entries) && entries.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var entry in entries.EnumerateArray())
            {
                if (!entry.TryGetProperty("changes", out var changes) || changes.ValueKind != System.Text.Json.JsonValueKind.Array) continue;
                foreach (var change in changes.EnumerateArray())
                {
                    if (!change.TryGetProperty("value", out var value) ||
                        !value.TryGetProperty("statuses", out var statuses) ||
                        statuses.ValueKind != System.Text.Json.JsonValueKind.Array) continue;

                    foreach (var status in statuses.EnumerateArray())
                    {
                        var messageId = status.TryGetProperty("id", out var id) ? id.GetString() : null;
                        var state = status.TryGetProperty("status", out var stateElement) ? stateElement.GetString() : null;
                        var recipient = status.TryGetProperty("recipient_id", out var recipientElement) ? recipientElement.GetString() : null;
                        logger.LogInformation("WhatsApp delivery callback: message {MessageId}, status {Status}, recipient ending {LastFour}.",
                            messageId, state, recipient is { Length: > 4 } ? recipient[^4..] : "****");
                        if (!string.IsNullOrWhiteSpace(messageId) && !string.IsNullOrWhiteSpace(state))
                        {
                            var exists = await db.WhatsAppDeliveryStatuses.AnyAsync(
                                x => x.ProviderMessageId == messageId && x.Status == state, ct);
                            if (!exists)
                            {
                                DateTimeOffset? providerTime = null;
                                if (status.TryGetProperty("timestamp", out var timestampElement) &&
                                    long.TryParse(timestampElement.GetString(), out var unixSeconds) &&
                                    unixSeconds >= 0 && unixSeconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds())
                                    providerTime = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);

                                string? errorCode = null;
                                string? errorTitle = null;
                                if (status.TryGetProperty("errors", out var errors) && errors.ValueKind == System.Text.Json.JsonValueKind.Array &&
                                    errors.GetArrayLength() > 0 && errors[0].ValueKind == System.Text.Json.JsonValueKind.Object)
                                {
                                    var firstError = errors[0];
                                    if (firstError.TryGetProperty("code", out var codeElement))
                                        errorCode = codeElement.ToString();
                                    if (firstError.TryGetProperty("title", out var titleElement))
                                        errorTitle = titleElement.GetString();
                                }

                                db.WhatsAppDeliveryStatuses.Add(new WhatsAppDeliveryStatus
                                {
                                    ProviderMessageId = messageId,
                                    Status = state,
                                    RecipientLastFour = recipient is { Length: > 4 } ? recipient[^4..] : recipient,
                                    ProviderTimestamp = providerTime,
                                    ErrorCode = errorCode,
                                    ErrorTitle = errorTitle
                                });
                            }
                        }
                        statusCount++;
                    }
                }
            }
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Accepted verified WhatsApp webhook with {StatusCount} delivery status updates.", statusCount);
        return Results.Ok(new { received = true });
    }
    catch (System.Text.Json.JsonException)
    {
        return Results.BadRequest(new { error = "Invalid webhook JSON." });
    }
});

app.MapPost("/api/admin/session/login", async (HttpContext http, LoginRequest body) =>
{
    var configuredKey = app.Configuration["Admin:ApiKey"];
    if (string.IsNullOrWhiteSpace(configuredKey) || configuredKey.Length < 32 || string.IsNullOrWhiteSpace(body.ApiKey))
        return Results.Unauthorized();

    var expected = Encoding.UTF8.GetBytes(configuredKey);
    var supplied = Encoding.UTF8.GetBytes(body.ApiKey);
    if (expected.Length != supplied.Length || !CryptographicOperations.FixedTimeEquals(expected, supplied))
        return Results.Unauthorized();

    var claims = new[] { new Claim(ClaimTypes.NameIdentifier, "seller-admin"), new Claim(ClaimTypes.Name, "LinaKids Seller"), new Claim(ClaimTypes.Role, "Admin") };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
        new AuthenticationProperties { IsPersistent = false, AllowRefresh = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });
    http.Response.Headers["Cache-Control"] = "no-store";
    return Results.Ok(new { authenticated = true, expiresInHours = 8 });
}).DisableAntiforgery().RequireRateLimiting("admin-login");

app.MapGet("/api/admin/session", (HttpContext http) =>
{
    http.Response.Headers["Cache-Control"] = "no-store";
    return Results.Ok(new { authenticated = http.User.Identity?.IsAuthenticated == true });
});

app.MapPost("/api/admin/session/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    http.Response.Headers["Cache-Control"] = "no-store";
    return Results.Ok(new { authenticated = false });
}).RequireAuthorization();

app.MapPost("/api/orders", async (
    HttpRequest request,
    AppDbContext db,
    PrivateFileStorage storage,
    CancellationToken ct) =>
{
    if (!request.HasFormContentType) return Results.BadRequest(new { error = "multipart/form-data is required." });
    var form = await request.ReadFormAsync(ct);
    string Value(string key) => form[key].ToString().Trim();

    var first = Value("firstName");
    var last = Value("lastName");
    var phone = NormalizeDigits(Value("phone"));
    var address = Value("address");
    var postal = NormalizeDigits(Value("postalCode"));
    var amountText = NormalizeDigits(Value("claimedAmountRial"));

    if (first.Length is < 2 or > 80 || last.Length is < 2 or > 100 ||
        phone.Length is < 8 or > 24 || !Regex.IsMatch(phone, @"^\+?[0-9][0-9\s()-]{6,22}$") || address.Length is < 8 or > 1000 ||
        postal.Length is < 5 or > 20 || !long.TryParse(amountText, out var amount) || amount <= 0)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["form"] = ["Please provide valid customer details and a positive amount in Rials."] });

    var product = form.Files.GetFile("productImage");
    var receipt = form.Files.GetFile("paymentReceipt");
    if (product is null || receipt is null)
        return Results.BadRequest(new { error = "Both productImage and paymentReceipt are required." });

    string productPath;
    string receiptPath;
    try
    {
        productPath = await storage.SaveImageAsync(product, ct);
        try { receiptPath = await storage.SaveImageAsync(receipt, ct); }
        catch
        {
            storage.DeleteIfExists(productPath);
            throw;
        }
    }
    catch (InvalidOperationException ex) { return Results.BadRequest(new { error = ex.Message }); }

    var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    var order = new Order
    {
        OrderNumber = $"LK-{DateTime.UtcNow:yyMMdd}-{RandomNumberGenerator.GetInt32(100000, 999999)}",
        TrackingTokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant(),
        CustomerFirstName = first,
        CustomerLastName = last,
        Phone = phone,
        Address = address,
        PostalCode = postal,
        ClaimedAmountRial = amount,
        ProductImagePath = productPath,
        PaymentReceiptPath = receiptPath
    };

    try
    {
        db.Orders.Add(order);
        db.NotificationOutbox.Add(new NotificationOutbox { OrderId = order.Id, NotificationType = "SellerNewOrder" });
        await db.SaveChangesAsync(ct);
    }
    catch
    {
        storage.DeleteIfExists(productPath);
        storage.DeleteIfExists(receiptPath);
        throw;
    }

    return Results.Created($"/api/orders/track/{token}", new
    {
        orderNumber = order.OrderNumber,
        trackingToken = token,
        status = order.Status.ToString(),
        message = "Your order was received. Payment is pending manual verification."
    });
})
    .DisableAntiforgery()
    .RequireRateLimiting("order-submit");

app.MapGet("/api/push/public-key", (IConfiguration config) =>
{
    var key = config["WebPush:PublicKey"];
    var privateKey = config["WebPush:PrivateKey"];
    return string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(privateKey)
        ? Results.NotFound(new { enabled = false })
        : Results.Ok(new { enabled = true, publicKey = key });
});

app.MapPost("/api/orders/track/{token}/push-subscription", async (
    string token,
    PushSubscriptionRequest body,
    AppDbContext db,
    IDataProtectionProvider protectionProvider,
    HttpContext http,
    CancellationToken ct) =>
{
    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    var order = await db.Orders.SingleOrDefaultAsync(x => x.TrackingTokenHash == hash, ct);
    if (order is null) return Results.NotFound();
    if (!Uri.TryCreate(body.Endpoint, UriKind.Absolute, out var endpoint) ||
        endpoint.UserInfo.Length > 0 || body.Endpoint.Length > 2048 ||
        !(endpoint.Scheme == Uri.UriSchemeHttps && endpoint.Port == 443 && IsAllowedPushEndpointHost(endpoint.IdnHost)) &&
        !(http.Request.IsHttps == false && endpoint.IsLoopback && endpoint.Scheme == Uri.UriSchemeHttp) ||
        endpoint.Host.Length > 253 ||
        body.Keys is null || string.IsNullOrWhiteSpace(body.Keys.P256dh) || body.Keys.P256dh.Length > 256 ||
        string.IsNullOrWhiteSpace(body.Keys.Auth) || body.Keys.Auth.Length > 128)
        return Results.BadRequest(new { error = "Invalid push subscription." });

    var subscription = await db.WebPushSubscriptions.SingleOrDefaultAsync(x => x.Endpoint == body.Endpoint, ct);
    if (subscription is null)
    {
        subscription = new WebPushSubscription { OrderId = order.Id, Endpoint = body.Endpoint };
        db.WebPushSubscriptions.Add(subscription);
    }
    else if (subscription.OrderId != order.Id)
    {
        return Results.Conflict(new { error = "This browser subscription is already linked to another order." });
    }

    subscription.P256dh = body.Keys.P256dh;
    subscription.Auth = body.Keys.Auth;
    subscription.ProtectedTrackingToken = protectionProvider.CreateProtector("LinaKids.TrackingToken.v1").Protect(token);
    await db.SaveChangesAsync(ct);
    return Results.Created("/api/push/subscriptions", new { subscribed = true });
}).DisableAntiforgery();

app.MapGet("/api/orders/track/{token}", async (string token, HttpContext http, AppDbContext db, CancellationToken ct) =>
{
    http.Response.Headers["Cache-Control"] = "no-store";
    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.TrackingTokenHash == hash, ct);
    if (order is null) return Results.NotFound(new { error = "Order not found." });
    return Results.Ok(new { orderNumber = order.OrderNumber, status = order.Status.ToString(), sellerMessage = order.SellerMessage, updatedAt = order.UpdatedAt });
});

var admin = app.MapGroup("/api/admin").RequireAuthorization();

admin.MapGet("/orders", async (AppDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Orders.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(200)
        .Select(x => new { x.Id, x.OrderNumber, x.CustomerFirstName, x.CustomerLastName, x.Phone, x.Address, x.PostalCode, x.ClaimedAmountRial, x.Status, x.CreatedAt, x.SellerMessage })
        .ToListAsync(ct)));

admin.MapGet("/delivery-statuses", async (AppDbContext db, CancellationToken ct) =>
    Results.Ok(await db.WhatsAppDeliveryStatuses.AsNoTracking()
        .OrderByDescending(x => x.ReceivedAt).Take(200)
        .Select(x => new { x.ProviderMessageId, x.Status, x.RecipientLastFour, x.ProviderTimestamp, x.ErrorCode, x.ErrorTitle, x.ReceivedAt })
        .ToListAsync(ct)));

admin.MapGet("/notifications", async (AppDbContext db, CancellationToken ct) =>
    Results.Ok(await db.NotificationOutbox.AsNoTracking()
        .OrderByDescending(x => x.CreatedAt).Take(100)
        .Select(x => new
        {
            x.Id,
            x.Order.OrderNumber,
            x.NotificationType,
            x.Attempts,
            x.LastError,
            x.CreatedAt,
            x.NextAttemptAt,
            x.SentAt,
            x.FailedAt
        }).ToListAsync(ct)));

admin.MapPost("/notifications/{id:guid}/retry", async (Guid id, AppDbContext db, CancellationToken ct) =>
{
    var notification = await db.NotificationOutbox.SingleOrDefaultAsync(x => x.Id == id, ct);
    if (notification is null) return Results.NotFound();
    if (notification.SentAt is not null) return Results.Conflict(new { error = "Notification was already accepted by the provider." });
    notification.Attempts = 0;
    notification.FailedAt = null;
    notification.LastError = null;
    notification.NextAttemptAt = DateTimeOffset.UtcNow;
    await db.SaveChangesAsync(ct);
    return Results.Accepted();
});

admin.MapGet("/orders/{id:guid}/images/{kind}", async (Guid id, string kind, AppDbContext db, IConfiguration config, CancellationToken ct) =>
{
    var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
    if (order is null) return Results.NotFound();
    var fileName = kind == "product" ? order.ProductImagePath : kind == "receipt" ? order.PaymentReceiptPath : null;
    if (fileName is null) return Results.BadRequest();
    var configuredRoot = config["Storage:PrivatePath"] ?? Path.Combine("private", "uploads");
    var root = Path.IsPathRooted(configuredRoot)
        ? configuredRoot
        : Path.GetFullPath(configuredRoot, app.Environment.ContentRootPath);
    var path = Path.Combine(root, fileName);
    var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "application/octet-stream"
    };
    return File.Exists(path) ? Results.File(path, contentType) : Results.NotFound();
});

admin.MapPost("/orders/{id:guid}/decision", async (Guid id, DecisionRequest body, AppDbContext db, CancellationToken ct) =>
{
    if (body.Status is not ("PaymentApproved" or "PaymentRejected"))
        return Results.BadRequest(new { error = "Status must be PaymentApproved or PaymentRejected." });
    if (body.Message?.Length > 2000) return Results.BadRequest(new { error = "Message is too long." });

    var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct);
    if (order is null) return Results.NotFound();
    if (order.Status != OrderStatus.PendingReview)
        return Results.Conflict(new { error = "This order has already been reviewed." });

    order.Status = body.Status == "PaymentApproved" ? OrderStatus.PaymentApproved : OrderStatus.PaymentRejected;
    order.SellerMessage = body.Message?.Trim();
    order.ReviewedAt = DateTimeOffset.UtcNow;
    order.UpdatedAt = DateTimeOffset.UtcNow;
    db.NotificationOutbox.Add(new NotificationOutbox { OrderId = order.Id, NotificationType = "CustomerStatus" });
    if (await db.WebPushSubscriptions.AnyAsync(x => x.OrderId == order.Id, ct))
        db.NotificationOutbox.Add(new NotificationOutbox { OrderId = order.Id, NotificationType = "CustomerPush" });
    await db.SaveChangesAsync(ct);
    return Results.Ok(new { order.OrderNumber, status = order.Status.ToString(), order.SellerMessage });
});

static bool IsAllowedPushEndpointHost(string host)
{
    host = host.ToLowerInvariant();
    return host == "fcm.googleapis.com" ||
        host == "updates.push.services.mozilla.com" ||
        host.EndsWith(".push.services.mozilla.com", StringComparison.Ordinal) ||
        host == "web.push.apple.com" ||
        host.EndsWith(".notify.windows.com", StringComparison.Ordinal);
}

static string NormalizeDigits(string value) => string.Concat(value.Select(character => character switch
{
    >= '۰' and <= '۹' => (char)('0' + character - '۰'),
    >= '٠' and <= '٩' => (char)('0' + character - '٠'),
    _ => character
}));

// Keep the management route isolated from the customer form. If the exported admin
// document is missing, never silently serve the customer-facing index.html at /admin.
app.MapGet("/admin", () => Results.Redirect("/admin/"));
app.MapFallbackToFile("/admin/{*path:nonfile}", "admin/index.html");

// Client-side tracking routes and the public order form use the application shell.
app.MapFallbackToFile("index.html");

app.Run();

record DecisionRequest(string Status, string? Message);
record LoginRequest(string ApiKey);
record PushSubscriptionRequest(string Endpoint, PushSubscriptionKeys? Keys);
record PushSubscriptionKeys(string P256dh, string Auth);
