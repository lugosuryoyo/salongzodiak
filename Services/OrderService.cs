using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SalongZodiak.Data;

namespace SalongZodiak.Services;

public class CheckoutFormModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public DateOnly? PickupDate { get; set; }
    public string PickupSlot { get; set; } = string.Empty;
    public string PickupSlotSummary { get; set; } = string.Empty;
    public string CustomerNote { get; set; } = string.Empty;
}

public record CheckoutResult(bool Success, string? RedirectUrl, string? OrderNumber, string? ErrorMessage);

public class OrderService(
    IDbContextFactory<AppDbContext> dbFactory,
    StripeCheckoutService stripeCheckoutService)
{
    public async Task<CheckoutResult> CreateOrderAndStartStripeCheckoutAsync(
        IReadOnlyList<CartItem> cartItems,
        CheckoutFormModel form,
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        if (cartItems.Count == 0)
        {
            return new CheckoutResult(false, null, null, "Din varukorg är tom.");
        }

        if (string.IsNullOrWhiteSpace(form.PickupSlotSummary))
        {
            return new CheckoutResult(false, null, null, "Välj dag och hämtningstid i salongen.");
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var productIds = cartItems.Select(c => c.ProductId).Distinct().ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id) && p.IsActive)
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var orderItems = new List<OrderItem>();
        foreach (var item in cartItems)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                return new CheckoutResult(false, null, null, $"Produkten \"{item.Name}\" är inte längre tillgänglig.");
            }

            if (product.StockQuantity < item.Quantity)
            {
                return new CheckoutResult(false, null, null, $"Endast {product.StockQuantity} st kvar i lager av \"{product.Name}\".");
            }

            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                VolumeText = product.VolumeText,
                UnitPriceSek = product.PriceSek,
                Quantity = item.Quantity
            });
        }

        var subtotal = orderItems.Sum(i => i.UnitPriceSek * i.Quantity);

        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),
            Status = OrderStatus.PendingPayment,
            DeliveryMethod = DeliveryMethod.Pickup,
            CustomerName = form.CustomerName.Trim(),
            CustomerEmail = form.CustomerEmail.Trim(),
            CustomerPhone = form.CustomerPhone.Trim(),
            ShippingAddress = $"Upphämtning: {form.PickupSlotSummary.Trim()}",
            PickupDate = form.PickupDate,
            PickupSlot = form.PickupSlot.Trim(),
            PostalCode = "702 11",
            City = "Vågengallerian, Örebro",
            CustomerNote = form.CustomerNote.Trim(),
            SubtotalSek = subtotal,
            ShippingSek = 0,
            TotalSek = subtotal,
            Currency = "sek",
            Items = orderItems
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        var cleanBaseUrl = baseUrl.TrimEnd('/');
        var successUrl = $"{cleanBaseUrl}/order/tack/{order.OrderNumber}";
        var cancelUrl = $"{cleanBaseUrl}/order/avbruten/{order.OrderNumber}";

        try
        {
            var session = await stripeCheckoutService.CreateCheckoutSessionAsync(
                order, successUrl, cancelUrl, cancellationToken);

            order.StripeSessionId = session.Id;
            await db.SaveChangesAsync(cancellationToken);

            return new CheckoutResult(true, session.Url, order.OrderNumber, null);
        }
        catch (Exception ex)
        {
            order.Status = OrderStatus.Failed;
            await db.SaveChangesAsync(cancellationToken);
            return new CheckoutResult(false, null, order.OrderNumber, ex.Message);
        }
    }

    public async Task<Order?> GetAndVerifyOrderAsync(string orderNumber, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken);

        if (order is null)
        {
            return null;
        }

        if (order.Status == OrderStatus.PendingPayment &&
            !string.IsNullOrWhiteSpace(order.StripeSessionId) &&
            stripeCheckoutService.IsConfigured)
        {
            try
            {
                var session = await stripeCheckoutService.GetSessionAsync(order.StripeSessionId, cancellationToken);
                if (session is not null && string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
                {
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
                }
            }
            catch
            {
                // Ignore transient verification errors; webhook remains backup
            }
        }

        return order;
    }

    private static string GenerateOrderNumber()
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(2));
        return $"ZDK-{DateTime.UtcNow:yyyyMMdd}-{token}";
    }
}
