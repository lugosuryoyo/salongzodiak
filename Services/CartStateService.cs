using SalongZodiak.Data;

namespace SalongZodiak.Services;

public class CartItem
{
    public int ProductId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string VolumeText { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public int UnitPriceSek { get; set; }
    public int Quantity { get; set; }
    public int MaxStock { get; set; }
}

public class CartStateService
{
    private readonly List<CartItem> _items = [];

    public IReadOnlyList<CartItem> Items => _items;
    public bool IsDrawerOpen { get; private set; }
    public int TotalCount => _items.Sum(i => i.Quantity);
    public int SubtotalSek => _items.Sum(i => i.UnitPriceSek * i.Quantity);

    public event Action? OnChange;

    public void AddProduct(Product product, int quantity = 1, bool openDrawer = true)
    {
        if (quantity <= 0 || product.StockQuantity <= 0) return;

        var existing = _items.FirstOrDefault(i => i.ProductId == product.Id);
        if (existing is not null)
        {
            existing.Quantity = Math.Min(existing.Quantity + quantity, product.StockQuantity);
            existing.UnitPriceSek = product.PriceSek;
            existing.MaxStock = product.StockQuantity;
        }
        else
        {
            _items.Add(new CartItem
            {
                ProductId = product.Id,
                Slug = product.Slug,
                Name = product.Name,
                Brand = product.Brand,
                VolumeText = product.VolumeText,
                ImageUrl = product.ImageUrl,
                UnitPriceSek = product.PriceSek,
                Quantity = Math.Min(quantity, product.StockQuantity),
                MaxStock = product.StockQuantity
            });
        }

        if (openDrawer)
        {
            IsDrawerOpen = true;
        }

        NotifyChanged();
    }

    public void UpdateQuantity(int productId, int quantity)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null) return;

        if (quantity <= 0)
        {
            _items.Remove(item);
        }
        else
        {
            item.Quantity = Math.Min(quantity, item.MaxStock);
        }

        NotifyChanged();
    }

    public void RemoveItem(int productId)
    {
        _items.RemoveAll(i => i.ProductId == productId);
        NotifyChanged();
    }

    public void Clear()
    {
        _items.Clear();
        IsDrawerOpen = false;
        NotifyChanged();
    }

    public void OpenDrawer()
    {
        IsDrawerOpen = true;
        NotifyChanged();
    }

    public void CloseDrawer()
    {
        IsDrawerOpen = false;
        NotifyChanged();
    }

    private void NotifyChanged() => OnChange?.Invoke();
}
