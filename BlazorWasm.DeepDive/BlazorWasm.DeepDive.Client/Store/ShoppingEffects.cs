using Fluxor;
using BlazorWasm.DeepDive.Client.Models;
using Microsoft.Extensions.Logging;

namespace BlazorWasm.DeepDive.Client.Store
{
    // ==================== ASYNC ACTIONS ====================

    /// <summary>
    /// Action to simulate async product loading
    /// </summary>
    public class LoadProductsAction { }

    /// <summary>
    /// Action dispatched when products are successfully loaded
    /// </summary>
    public class LoadProductsSuccessAction
    {
        public List<Product> Products { get; }

        public LoadProductsSuccessAction(List<Product> products)
        {
            Products = products;
        }
    }

    /// <summary>
    /// Action dispatched when product loading fails
    /// </summary>
    public class LoadProductsFailureAction
    {
        public string ErrorMessage { get; }

        public LoadProductsFailureAction(string errorMessage)
        {
            ErrorMessage = errorMessage;
        }
    }

    /// <summary>
    /// Action to simulate async cart checkout
    /// </summary>
    public class CheckoutCartAction
    {
        public string PaymentMethod { get; }

        public CheckoutCartAction(string paymentMethod)
        {
            PaymentMethod = paymentMethod;
        }
    }

    /// <summary>
    /// Action dispatched when checkout is successful
    /// </summary>
    public class CheckoutSuccessAction
    {
        public string OrderId { get; }
        public decimal Total { get; }

        public CheckoutSuccessAction(string orderId, decimal total)
        {
            OrderId = orderId;
            Total = total;
        }
    }

    /// <summary>
    /// Action dispatched when checkout fails
    /// </summary>
    public class CheckoutFailureAction
    {
        public string ErrorMessage { get; }

        public CheckoutFailureAction(string errorMessage)
        {
            ErrorMessage = errorMessage;
        }
    }

    // ==================== EFFECTS ====================

    /// <summary>
    /// Effects for handling side effects and async operations in the shopping store
    /// Effects are pure functions that handle side effects like API calls, logging, etc.
    /// </summary>
    public class ShoppingEffects
    {
        private readonly ILogger<ShoppingEffects> _logger;

        public ShoppingEffects(ILogger<ShoppingEffects> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Effect to handle async product loading
        /// Simulates API call to load products
        /// </summary>
        [EffectMethod]
        public async Task HandleLoadProductsAction(LoadProductsAction action, IDispatcher dispatcher)
        {
            _logger.LogInformation("🔄 Fluxor Effect: Loading products...");
            
            try
            {
                // Set loading state
                dispatcher.Dispatch(new SetLoadingAction(true));

                // Simulate API delay
                await Task.Delay(1500);

                // Simulate loading products from API
                var products = new List<Product>
                {
                    new() { Id = 1, Name = "Blazor WebAssembly Book", Price = 49.99m, Category = "Books", StockQuantity = 15, Description = "Learn WASM development", ImageUrl = "book.jpg" },
                    new() { Id = 2, Name = ".NET 8 Course", Price = 99.99m, Category = "Courses", StockQuantity = 100, Description = "Complete .NET training", ImageUrl = "course.jpg" },
                    new() { Id = 3, Name = "Developer T-Shirt", Price = 24.99m, Category = "Apparel", StockQuantity = 50, Description = "Comfortable coding gear", ImageUrl = "tshirt.jpg" },
                    new() { Id = 4, Name = "Programming Mug", Price = 14.99m, Category = "Accessories", StockQuantity = 30, Description = "Coffee-powered coding", ImageUrl = "mug.jpg" },
                    new() { Id = 5, Name = "Mechanical Keyboard", Price = 129.99m, Category = "Hardware", StockQuantity = 8, Description = "Premium typing experience", ImageUrl = "keyboard.jpg" },
                    new() { Id = 6, Name = "Redux DevTools Guide", Price = 19.99m, Category = "Books", StockQuantity = 25, Description = "Master time-travel debugging", ImageUrl = "redux.jpg" },
                    new() { Id = 7, Name = "Fluxor Workshop", Price = 79.99m, Category = "Courses", StockQuantity = 15, Description = "Advanced state management", ImageUrl = "fluxor.jpg" }
                };

                _logger.LogInformation("✅ Fluxor Effect: Products loaded successfully ({Count} products)", products.Count);
                
                // Dispatch success action
                dispatcher.Dispatch(new LoadProductsSuccessAction(products));
                dispatcher.Dispatch(new SetLoadingAction(false));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Fluxor Effect: Failed to load products");
                
                // Dispatch failure action
                dispatcher.Dispatch(new LoadProductsFailureAction($"Failed to load products: {ex.Message}"));
                dispatcher.Dispatch(new SetLoadingAction(false));
            }
        }

        /// <summary>
        /// Effect to handle async cart checkout
        /// Simulates payment processing and order creation
        /// </summary>
        [EffectMethod]
        public async Task HandleCheckoutCartAction(CheckoutCartAction action, IDispatcher dispatcher)
        {
            _logger.LogInformation("🔄 Fluxor Effect: Processing checkout with {PaymentMethod}...", action.PaymentMethod);
            
            try
            {
                // Set loading state
                dispatcher.Dispatch(new SetLoadingAction(true));

                // Simulate payment processing delay
                await Task.Delay(2000);

                // Simulate random checkout failure (10% chance)
                if (Random.Shared.Next(1, 11) == 1)
                {
                    throw new Exception("Payment declined - insufficient funds");
                }

                // Generate order ID
                var orderId = $"ORD-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
                
                _logger.LogInformation("✅ Fluxor Effect: Checkout successful - Order {OrderId}", orderId);
                
                // Dispatch success action
                dispatcher.Dispatch(new CheckoutSuccessAction(orderId, 0)); // Total will be calculated from state
                dispatcher.Dispatch(new SetLoadingAction(false));
                
                // Clear cart after successful checkout
                await Task.Delay(500);
                dispatcher.Dispatch(new ClearCartAction());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Fluxor Effect: Checkout failed");
                
                // Dispatch failure action
                dispatcher.Dispatch(new CheckoutFailureAction($"Checkout failed: {ex.Message}"));
                dispatcher.Dispatch(new SetLoadingAction(false));
            }
        }

        /// <summary>
        /// Effect to automatically update shipping when cart changes
        /// This demonstrates reactive side effects
        /// </summary>
        [EffectMethod]
        public Task HandleAddToCartAction(AddToCartAction action, IDispatcher dispatcher)
        {
            _logger.LogInformation("🔄 Fluxor Effect: Auto-updating shipping after adding {ProductName}", action.Product.Name);
            
            // Automatically update shipping cost after adding to cart
            dispatcher.Dispatch(new UpdateShippingAction());
            
            return Task.CompletedTask;
        }

        /// <summary>
        /// Effect to automatically update shipping when items are removed
        /// </summary>
        [EffectMethod]
        public Task HandleRemoveFromCartAction(RemoveFromCartAction action, IDispatcher dispatcher)
        {
            _logger.LogInformation("🔄 Fluxor Effect: Auto-updating shipping after removing product {ProductId}", action.ProductId);
            
            // Automatically update shipping cost after removing from cart
            dispatcher.Dispatch(new UpdateShippingAction());
            
            return Task.CompletedTask;
        }

        /// <summary>
        /// Effect to log all cart operations for analytics
        /// This demonstrates observational side effects
        /// </summary>
        [EffectMethod]
        public Task HandleClearCartAction(ClearCartAction action, IDispatcher dispatcher)
        {
            _logger.LogInformation("📊 Fluxor Effect: Cart cleared - Analytics event logged");
            
            // In a real app, you might send analytics events here
            // Example: analytics.Track("CartCleared", new { timestamp = DateTime.Now });
            
            return Task.CompletedTask;
        }
    }

    // ==================== ADDITIONAL REDUCERS FOR ASYNC ACTIONS ====================

    public static partial class ShoppingReducers
    {
        /// <summary>
        /// Handles successful product loading
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceLoadProductsSuccessAction(ShoppingState state, LoadProductsSuccessAction action)
        {
            var newAppState = CloneAppState(state.AppState);
            newAppState.Products = action.Products;
            newAppState.IsLoading = false;
            newAppState.ErrorMessage = null;
            newAppState.LastAction = DateTime.Now;

            return new ShoppingState(newAppState, true);
        }

        /// <summary>
        /// Handles failed product loading
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceLoadProductsFailureAction(ShoppingState state, LoadProductsFailureAction action)
        {
            var newAppState = CloneAppState(state.AppState);
            newAppState.IsLoading = false;
            newAppState.ErrorMessage = action.ErrorMessage;
            newAppState.LastAction = DateTime.Now;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles successful checkout
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceCheckoutSuccessAction(ShoppingState state, CheckoutSuccessAction action)
        {
            var newAppState = CloneAppState(state.AppState);
            newAppState.IsLoading = false;
            newAppState.ErrorMessage = null;
            newAppState.LastAction = DateTime.Now;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles failed checkout
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceCheckoutFailureAction(ShoppingState state, CheckoutFailureAction action)
        {
            var newAppState = CloneAppState(state.AppState);
            newAppState.IsLoading = false;
            newAppState.ErrorMessage = action.ErrorMessage;
            newAppState.LastAction = DateTime.Now;

            return new ShoppingState(newAppState, state.IsInitialized);
        }
    }
}
