using Microsoft.Extensions.Options;
using SalongZodiak.Data;
using Stripe;
using Stripe.Checkout;

namespace SalongZodiak.Services;

public class StripeCheckoutService(IOptions<StripeOptions> options)
{
    private readonly StripeOptions _options = options.Value;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.SecretKey);

    public bool IsTestMode =>
        _options.SecretKey.StartsWith("sk_test_", StringComparison.Ordinal) ||
        _options.SecretKey.StartsWith("rk_test_", StringComparison.Ordinal);

    public async Task<Session> CreateCheckoutSessionAsync(
        Order order,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.SecretKey))
        {
            throw new InvalidOperationException(
                "Stripe:SecretKey är inte konfigurerad. Sätt miljövariabeln Stripe__SecretKey.");
        }

        var lineItems = order.Items.Select(item => new SessionLineItemOptions
        {
            Quantity = item.Quantity,
            PriceData = new SessionLineItemPriceDataOptions
            {
                Currency = order.Currency,
                UnitAmount = item.UnitPriceSek * 100L,
                ProductData = new SessionLineItemPriceDataProductDataOptions
                {
                    Name = item.ProductName,
                    Description = string.IsNullOrWhiteSpace(item.VolumeText) ? null : item.VolumeText
                }
            }
        }).ToList();

        if (order.ShippingSek > 0)
        {
            lineItems.Add(new SessionLineItemOptions
            {
                Quantity = 1,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = order.Currency,
                    UnitAmount = order.ShippingSek * 100L,
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = "Frakt (Hemleverans / Ombud)"
                    }
                }
            });
        }

        var createOptions = new SessionCreateOptions
        {
            Mode = "payment",
            ClientReferenceId = order.Id.ToString(),
            CustomerEmail = order.CustomerEmail,
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            Locale = "sv",
            LineItems = lineItems,
            Metadata = new Dictionary<string, string>
            {
                ["orderId"] = order.Id.ToString(),
                ["orderNumber"] = order.OrderNumber,
                ["pickup"] = order.ShippingAddress
            }
        };

        var hasConnectedAccount = !string.IsNullOrWhiteSpace(_options.ConnectedAccountId);
        if (hasConnectedAccount && _options.ApplicationFeeBps > 0)
        {
            var totalOre = order.TotalSek * 100L;
            var fee = totalOre * _options.ApplicationFeeBps / 10_000L;
            if (fee > 0 && fee < totalOre)
            {
                createOptions.PaymentIntentData = new SessionPaymentIntentDataOptions
                {
                    ApplicationFeeAmount = fee
                };
            }
        }

        var requestOptions = hasConnectedAccount
            ? new RequestOptions { StripeAccount = _options.ConnectedAccountId }
            : null;

        var service = new SessionService(new StripeClient(_options.SecretKey));
        return await service.CreateAsync(createOptions, requestOptions, cancellationToken);
    }

    public async Task<Session?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.SecretKey) || string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        var requestOptions = !string.IsNullOrWhiteSpace(_options.ConnectedAccountId)
            ? new RequestOptions { StripeAccount = _options.ConnectedAccountId }
            : null;

        var service = new SessionService(new StripeClient(_options.SecretKey));
        return await service.GetAsync(sessionId, options: null, requestOptions: requestOptions, cancellationToken: cancellationToken);
    }
}
