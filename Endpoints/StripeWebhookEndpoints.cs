using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SalongZodiak.Data;
using SalongZodiak.Services;
using Stripe;
using Stripe.Checkout;

namespace SalongZodiak.Endpoints;

public static class StripeWebhookEndpoints
{
    public static IEndpointRouteBuilder MapStripeWebhookEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/stripe/webhook", HandleAsync);
        return app;
    }

    private static async Task<IResult> HandleAsync(
        HttpRequest httpRequest,
        AppDbContext db,
        IOptions<StripeOptions> stripeOptions,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger(typeof(StripeWebhookEndpoints));
        var options = stripeOptions.Value;

        if (string.IsNullOrWhiteSpace(options.WebhookSecret))
        {
            logger.LogError("Stripe:WebhookSecret is not configured.");
            return Results.StatusCode(StatusCodes.Status500InternalServerError);
        }

        using var reader = new StreamReader(httpRequest.Body);
        var json = await reader.ReadToEndAsync(cancellationToken);

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                json,
                httpRequest.Headers["Stripe-Signature"],
                options.WebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Rejected Stripe webhook with invalid signature or payload.");
            return Results.BadRequest();
        }

        if (!string.IsNullOrWhiteSpace(options.ConnectedAccountId) &&
            !string.Equals(stripeEvent.Account, options.ConnectedAccountId, StringComparison.Ordinal))
        {
            logger.LogInformation("Ignoring Stripe event {EventId} from account {Account}.", stripeEvent.Id, stripeEvent.Account ?? "(platform)");
            return Results.Ok();
        }

        switch (stripeEvent.Type)
        {
            case "checkout.session.completed":
                await HandleSessionCompletedAsync(db, stripeEvent, logger, cancellationToken);
                break;

            case "checkout.session.expired":
                await HandleSessionExpiredAsync(db, stripeEvent, cancellationToken);
                break;

            case "payment_intent.payment_failed":
                if (stripeEvent.Data.Object is PaymentIntent intent)
                {
                    var order = await db.Orders.FirstOrDefaultAsync(
                        o => o.StripePaymentIntentId == intent.Id, cancellationToken);
                    if (order is not null && order.Status != OrderStatus.Paid)
                    {
                        order.Status = OrderStatus.Failed;
                        await db.SaveChangesAsync(cancellationToken);
                    }
                }
                break;
        }

        return Results.Ok();
    }

    private static async Task HandleSessionCompletedAsync(
        AppDbContext db,
        Event stripeEvent,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (stripeEvent.Data.Object is not Session session) return;

        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.StripeSessionId == session.Id, cancellationToken);

        if (order is null || order.Status == OrderStatus.Paid) return;

        order.Status = OrderStatus.Paid;
        order.PaidAtUtc = DateTime.UtcNow;
        order.StripePaymentIntentId ??= session.PaymentIntentId;

        var productIds = order.Items.Where(i => i.ProductId.HasValue).Select(i => i.ProductId!.Value).Distinct().ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var item in order.Items)
        {
            if (item.ProductId.HasValue && products.TryGetValue(item.ProductId.Value, out var product))
            {
                product.StockQuantity = Math.Max(0, product.StockQuantity - item.Quantity);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Order {OrderNumber} paid ({TotalSek} SEK).", order.OrderNumber, order.TotalSek);
    }

    private static async Task HandleSessionExpiredAsync(
        AppDbContext db,
        Event stripeEvent,
        CancellationToken cancellationToken)
    {
        if (stripeEvent.Data.Object is not Session session) return;

        var order = await db.Orders.FirstOrDefaultAsync(o => o.StripeSessionId == session.Id, cancellationToken);
        if (order is null || order.Status == OrderStatus.Paid) return;

        order.Status = OrderStatus.Expired;
        await db.SaveChangesAsync(cancellationToken);
    }
}
