using BlazorWasm.DeepDive.Client.Models;

namespace BlazorWasm.DeepDive.Client.Services
{
    /// <summary>
    /// Dependency Injection-based shopping cart service
    /// Demonstrates traditional scoped service pattern for state management
    /// </summary>
    public class ShoppingCartService : IDisposable
    {
        private AppState _state = new();
        
        // Events for reactive updates
        public event Action? OnChange;
        public event Action<string>? OnItemAdded;
        public event Action<string>? OnItemRemoved;
        public event Action<decimal>? OnTotalChanged;

        public AppState State => _state;

        public ShoppingCartService()
        {
            InitializeProducts();
            Console.WriteLine("🛒 ShoppingCartService created (DI Scoped)");
        }

        /// <summary>
        /// Initializes sample products for the demo
        /// </summary>
        private void InitializeProducts()
        {
            _state.Products = new List<Product>
            {
                new() { Id = 1, Name = "Blazor WebAssembly Book", Price = 49.99m, Category = "Books", StockQuantity = 15, Description = "Learn WASM development" },
                new() { Id = 2, Name = ".NET 8 Course", Price = 99.99m, Category = "Courses", StockQuantity = 100, Description = "Complete .NET training" },
                new() { Id = 3, Name = "Developer T-Shirt", Price = 24.99m, Category = "Apparel", StockQuantity = 50, Description = "Comfortable coding gear" },
                new() { Id = 4, Name = "Programming Mug", Price = 14.99m, Category = "Accessories", StockQuantity = 30, Description = "Coffee-powered coding" },
                new() { Id = 5, Name = "Mechanical Keyboard", Price = 129.99m, Category = "Hardware", StockQuantity = 8, Description = "Premium typing experience" }
            };
        }

        /// <summary>
        /// Adds a product to the cart or increases quantity if already exists
        /// </summary>
        public void AddToCart(Product product, int quantity = 1)
        {
            try
            {
                _state.IsLoading = true;
                _state.ErrorMessage = null;
                NotifyStateChanged();

                // Simulate async operation
                Thread.Sleep(100);

                var existingItem = _state.Cart.Items.FirstOrDefault(item => item.Product.Id == product.Id);
                
                if (existingItem != null)
                {
                    existingItem.Quantity += quantity;
                }
                else
                {
                    _state.Cart.Items.Add(new CartItem { Product = product, Quantity = quantity });
                }

                _state.Cart.LastUpdated = DateTime.Now;
                _state.LastAction = DateTime.Now;
                _state.IsLoading = false;

                OnItemAdded?.Invoke($"Added {product.Name} to cart");
                OnTotalChanged?.Invoke(_state.Cart.Total);
                NotifyStateChanged();
            }
            catch (Exception ex)
            {
                _state.ErrorMessage = $"Error adding to cart: {ex.Message}";
                _state.IsLoading = false;
                NotifyStateChanged();
            }
        }

        /// <summary>
        /// Removes a product from the cart or decreases quantity
        /// </summary>
        public void RemoveFromCart(int productId, int quantity = 1)
        {
            try
            {
                _state.IsLoading = true;
                NotifyStateChanged();

                var existingItem = _state.Cart.Items.FirstOrDefault(item => item.Product.Id == productId);
                
                if (existingItem != null)
                {
                    existingItem.Quantity -= quantity;
                    
                    if (existingItem.Quantity <= 0)
                    {
                        _state.Cart.Items.Remove(existingItem);
                        OnItemRemoved?.Invoke($"Removed {existingItem.Product.Name} from cart");
                    }
                    
                    _state.Cart.LastUpdated = DateTime.Now;
                    _state.LastAction = DateTime.Now;
                }

                _state.IsLoading = false;
                OnTotalChanged?.Invoke(_state.Cart.Total);
                NotifyStateChanged();
            }
            catch (Exception ex)
            {
                _state.ErrorMessage = $"Error removing from cart: {ex.Message}";
                _state.IsLoading = false;
                NotifyStateChanged();
            }
        }

        /// <summary>
        /// Clears all items from the cart
        /// </summary>
        public void ClearCart()
        {
            _state.Cart.Items.Clear();
            _state.Cart.LastUpdated = DateTime.Now;
            _state.LastAction = DateTime.Now;
            _state.ErrorMessage = null;
            
            OnTotalChanged?.Invoke(0m);
            NotifyStateChanged();
        }

        /// <summary>
        /// Updates customer information
        /// </summary>
        public void UpdateCustomer(string customerName)
        {
            _state.Cart.CustomerName = customerName;
            _state.LastAction = DateTime.Now;
            NotifyStateChanged();
        }

        /// <summary>
        /// Updates user preferences
        /// </summary>
        public void UpdatePreferences(UserPreferences preferences)
        {
            _state.Preferences = preferences;
            _state.LastAction = DateTime.Now;
            NotifyStateChanged();
        }

        /// <summary>
        /// Sets shipping cost based on cart total
        /// </summary>
        public void UpdateShipping()
        {
            _state.Cart.ShippingCost = _state.Cart.Total switch
            {
                >= 100m => 0m,      // Free shipping over $100
                >= 50m => 5.99m,    // Reduced shipping over $50
                _ => 9.99m          // Standard shipping
            };
            
            _state.Cart.LastUpdated = DateTime.Now;
            _state.LastAction = DateTime.Now;
            NotifyStateChanged();
        }

        /// <summary>
        /// Gets cart item by product ID
        /// </summary>
        public CartItem? GetCartItem(int productId)
        {
            return _state.Cart.Items.FirstOrDefault(item => item.Product.Id == productId);
        }

        /// <summary>
        /// Gets product by ID
        /// </summary>
        public Product? GetProduct(int productId)
        {
            return _state.Products.FirstOrDefault(p => p.Id == productId);
        }

        /// <summary>
        /// Filters products by category
        /// </summary>
        public List<Product> GetProductsByCategory(string category)
        {
            if (category == "All")
                return _state.Products;
                
            return _state.Products.Where(p => p.Category == category).ToList();
        }

        /// <summary>
        /// Notifies subscribers of state changes
        /// </summary>
        private void NotifyStateChanged()
        {
            OnChange?.Invoke();
        }

        /// <summary>
        /// Disposes of the service and logs cleanup
        /// </summary>
        public void Dispose()
        {
            OnChange = null;
            OnItemAdded = null;
            OnItemRemoved = null;
            OnTotalChanged = null;
            Console.WriteLine("🛒 ShoppingCartService disposed");
        }
    }
}
