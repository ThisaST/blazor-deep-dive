namespace BlazorWasm.DeepDive.Client.Models
{
    /// <summary>
    /// Represents a product in the shopping system
    /// </summary>
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public string Category { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public int StockQuantity { get; set; }
        public string Description { get; set; } = "";
    }

    /// <summary>
    /// Represents an item in the shopping cart with quantity
    /// </summary>
    public class CartItem
    {
        public Product Product { get; set; } = new();
        public int Quantity { get; set; }
        public decimal Subtotal => Product.Price * Quantity;
    }

    /// <summary>
    /// Represents the complete shopping cart state
    /// </summary>
    public class ShoppingCart
    {
        public List<CartItem> Items { get; set; } = new();
        public decimal Total => Items.Sum(item => item.Subtotal);
        public int TotalItems => Items.Sum(item => item.Quantity);
        public DateTime LastUpdated { get; set; } = DateTime.Now;
        public string CustomerName { get; set; } = "";
        public decimal ShippingCost { get; set; } = 0m;
        public decimal Tax => Total * 0.08m; // 8% tax
        public decimal GrandTotal => Total + ShippingCost + Tax;
    }

    /// <summary>
    /// User preferences for the shopping experience
    /// </summary>
    public class UserPreferences
    {
        public string Theme { get; set; } = "light";
        public string Currency { get; set; } = "USD";
        public bool ShowPrices { get; set; } = true;
        public string PreferredCategory { get; set; } = "All";
        public int ItemsPerPage { get; set; } = 12;
    }

    /// <summary>
    /// Complete application state for state management demos
    /// </summary>
    public class AppState
    {
        public ShoppingCart Cart { get; set; } = new();
        public List<Product> Products { get; set; } = new();
        public UserPreferences Preferences { get; set; } = new();
        public bool IsLoading { get; set; } = false;
        public string? ErrorMessage { get; set; }
        public DateTime LastAction { get; set; } = DateTime.Now;
    }
}
