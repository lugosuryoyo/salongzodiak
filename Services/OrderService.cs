using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SalongZodiak.Data;

namespace SalongZodiak.Services;

public class CheckoutFormModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Shipping;
    public string ShippingAddress { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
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

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var siteContent = await db.SiteContents.FirstOrDefaultAsync(cancellationToken) ?? new SiteContent();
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
        var shipping = form.DeliveryMethod == DeliveryMethod.Pickup
            ? 0
            : (subtotal >= siteContent.FreeShippingThresholdSek ? 0 : siteContent.ShippingFeeSek);

        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),
            Status = OrderStatus.PendingPayment,
            DeliveryMethod = form.DeliveryMethod,
            CustomerName = form.CustomerName.Trim(),
            CustomerEmail = form.CustomerEmail.Trim(),
            CustomerPhone = form.CustomerPhone.Trim(),
            ShippingAddress = form.DeliveryMethod == DeliveryMethod.Shipping ? form.ShippingAddress.Trim() : "Hämta i salong (Vågengallerian)",
            PostalCode = form.DeliveryMethod == DeliveryMethod.Shipping ? form.PostalCode.Trim() : "702 11",
            City = form.DeliveryMethod == DeliveryMethod.Shipping ? form.City.Trim() : "Örebro",
            CustomerNote = form.CustomerNote.Trim(),
            SubtotalSek = subtotal,
            ShippingSek = shipping,
            TotalSek = subtotal + shipping,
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

    private static string GenerateOrderNumber()
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(2));
        return $"ZDK-{DateTime.UtcNow:yyyyMMdd}-{token}";
    }
}
