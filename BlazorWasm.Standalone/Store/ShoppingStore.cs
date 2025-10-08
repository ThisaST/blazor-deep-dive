using Fluxor;
using BlazorWasm.Standalone.Models;
using static BlazorWasm.Standalone.Store.ShoppingEffects;

namespace BlazorWasm.Standalone.Store
{
    // ==================== STATE ====================
    
    /// <summary>
    /// Fluxor state for shopping cart management
    /// Demonstrates Redux-style immutable state management
    /// </summary>
    [FeatureState]
    public class ShoppingState
    {
        public AppState AppState { get; }
        public bool IsInitialized { get; }

        private ShoppingState() // Required by Fluxor
        {
            AppState = new AppState();
            IsInitialized = false;
        }

        public ShoppingState(AppState appState, bool isInitialized)
        {
            AppState = appState;
            IsInitialized = isInitialized;
        }

        /// <summary>
        /// Creates the initial state with sample products
        /// </summary>
        public static ShoppingState InitialState => new(
            new AppState
            {
                Products = new List<Product>
                {
                    new() { Id = 1, Name = "Blazor WebAssembly Book", Price = 49.99m, Category = "Books", StockQuantity = 15, Description = "Learn WASM development" },
                    new() { Id = 2, Name = ".NET 8 Course", Price = 99.99m, Category = "Courses", StockQuantity = 100, Description = "Complete .NET training" },
                    new() { Id = 3, Name = "Developer T-Shirt", Price = 24.99m, Category = "Apparel", StockQuantity = 50, Description = "Comfortable coding gear" },
                    new() { Id = 4, Name = "Programming Mug", Price = 14.99m, Category = "Accessories", StockQuantity = 30, Description = "Coffee-powered coding" },
                    new() { Id = 5, Name = "Mechanical Keyboard", Price = 129.99m, Category = "Hardware", StockQuantity = 8, Description = "Premium typing experience" }
                },
                Cart = new ShoppingCart(),
                Preferences = new UserPreferences()
            },
            true
        );
    }

    // ==================== ACTIONS ====================

    /// <summary>
    /// Action to add a product to the shopping cart
    /// </summary>
    public class AddToCartAction
    {
        public Product Product { get; }
        public int Quantity { get; }

        public AddToCartAction(Product product, int quantity = 1)
        {
            Product = product;
            Quantity = quantity;
        }
    }

    /// <summary>
    /// Action to remove a product from the shopping cart
    /// </summary>
    public class RemoveFromCartAction
    {
        public int ProductId { get; }
        public int Quantity { get; }

        public RemoveFromCartAction(int productId, int quantity = 1)
        {
            ProductId = productId;
            Quantity = quantity;
        }
    }

    /// <summary>
    /// Action to clear all items from the cart
    /// </summary>
    public class ClearCartAction { }

    /// <summary>
    /// Action to update customer information
    /// </summary>
    public class UpdateCustomerAction
    {
        public string CustomerName { get; }

        public UpdateCustomerAction(string customerName)
        {
            CustomerName = customerName;
        }
    }

    /// <summary>
    /// Action to update user preferences
    /// </summary>
    public class UpdatePreferencesAction
    {
        public UserPreferences Preferences { get; }

        public UpdatePreferencesAction(UserPreferences preferences)
        {
            Preferences = preferences;
        }
    }

    /// <summary>
    /// Action to set loading state
    /// </summary>
    public class SetLoadingAction
    {
        public bool IsLoading { get; }

        public SetLoadingAction(bool isLoading)
        {
            IsLoading = isLoading;
        }
    }

    /// <summary>
    /// Action to set error message
    /// </summary>
    public class SetErrorAction
    {
        public string? ErrorMessage { get; }

        public SetErrorAction(string? errorMessage)
        {
            ErrorMessage = errorMessage;
        }
    }

    /// <summary>
    /// Action to update shipping cost
    /// </summary>
    public class UpdateShippingAction { }

    // ==================== REDUCERS ====================

    /// <summary>
    /// Reducer for handling shopping cart actions
    /// Pure functions that return new state based on actions
    /// </summary>
    public static partial class ShoppingReducers
    {
        /// <summary>
        /// Handles adding items to the cart
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceAddToCartAction(ShoppingState state, AddToCartAction action)
        {
            var newCart = CloneCart(state.AppState.Cart);
            var existingItem = newCart.Items.FirstOrDefault(item => item.Product.Id == action.Product.Id);

            if (existingItem != null)
            {
                existingItem.Quantity += action.Quantity;
            }
            else
            {
                newCart.Items.Add(new CartItem 
                { 
                    Product = action.Product, 
                    Quantity = action.Quantity 
                });
            }

            newCart.LastUpdated = DateTime.Now;

            var newAppState = CloneAppState(state.AppState);
            newAppState.Cart = newCart;
            newAppState.LastAction = DateTime.Now;
            newAppState.ErrorMessage = null;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles removing items from the cart
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceRemoveFromCartAction(ShoppingState state, RemoveFromCartAction action)
        {
            var newCart = CloneCart(state.AppState.Cart);
            var existingItem = newCart.Items.FirstOrDefault(item => item.Product.Id == action.ProductId);

            if (existingItem != null)
            {
                existingItem.Quantity -= action.Quantity;

                if (existingItem.Quantity <= 0)
                {
                    newCart.Items.Remove(existingItem);
                }
            }

            newCart.LastUpdated = DateTime.Now;

            var newAppState = CloneAppState(state.AppState);
            newAppState.Cart = newCart;
            newAppState.LastAction = DateTime.Now;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles clearing the cart
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceClearCartAction(ShoppingState state, ClearCartAction action)
        {
            var newCart = new ShoppingCart
            {
                CustomerName = state.AppState.Cart.CustomerName,
                LastUpdated = DateTime.Now
            };

            var newAppState = CloneAppState(state.AppState);
            newAppState.Cart = newCart;
            newAppState.LastAction = DateTime.Now;
            newAppState.ErrorMessage = null;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles updating customer information
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceUpdateCustomerAction(ShoppingState state, UpdateCustomerAction action)
        {
            var newCart = CloneCart(state.AppState.Cart);
            newCart.CustomerName = action.CustomerName;
            newCart.LastUpdated = DateTime.Now;

            var newAppState = CloneAppState(state.AppState);
            newAppState.Cart = newCart;
            newAppState.LastAction = DateTime.Now;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles updating user preferences
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceUpdatePreferencesAction(ShoppingState state, UpdatePreferencesAction action)
        {
            var newAppState = CloneAppState(state.AppState);
            newAppState.Preferences = action.Preferences;
            newAppState.LastAction = DateTime.Now;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles setting loading state
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceSetLoadingAction(ShoppingState state, SetLoadingAction action)
        {
            var newAppState = CloneAppState(state.AppState);
            newAppState.IsLoading = action.IsLoading;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles setting error messages
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceSetErrorAction(ShoppingState state, SetErrorAction action)
        {
            var newAppState = CloneAppState(state.AppState);
            newAppState.ErrorMessage = action.ErrorMessage;

            return new ShoppingState(newAppState, state.IsInitialized);
        }

        /// <summary>
        /// Handles updating shipping cost based on cart total
        /// </summary>
        [ReducerMethod]
        public static ShoppingState ReduceUpdateShippingAction(ShoppingState state, UpdateShippingAction action)
        {
            var newCart = CloneCart(state.AppState.Cart);
            
            newCart.ShippingCost = newCart.Total switch
            {
                >= 100m => 0m,      // Free shipping over $100
                >= 50m => 5.99m,    // Reduced shipping over $50
                _ => 9.99m          // Standard shipping
            };

            newCart.LastUpdated = DateTime.Now;

            var newAppState = CloneAppState(state.AppState);
            newAppState.Cart = newCart;
            newAppState.LastAction = DateTime.Now;

               return new ShoppingState(newAppState, state.IsInitialized);
           }

           // ==================== HELPER METHODS ====================

        /// <summary>
        /// Creates a deep clone of the shopping cart for immutability
        /// </summary>
        private static ShoppingCart CloneCart(ShoppingCart cart)
        {
            return new ShoppingCart
            {
                Items = cart.Items.Select(item => new CartItem
                {
                    Product = item.Product, // Products are immutable
                    Quantity = item.Quantity
                }).ToList(),
                CustomerName = cart.CustomerName,
                ShippingCost = cart.ShippingCost,
                LastUpdated = cart.LastUpdated
            };
        }

        /// <summary>
        /// Creates a deep clone of the app state for immutability
        /// </summary>
        private static AppState CloneAppState(AppState appState)
        {
            return new AppState
            {
                Cart = appState.Cart, // Will be replaced by specific cloning
                Products = appState.Products, // Products are immutable
                Preferences = new UserPreferences
                {
                    Theme = appState.Preferences.Theme,
                    Currency = appState.Preferences.Currency,
                    ShowPrices = appState.Preferences.ShowPrices,
                    PreferredCategory = appState.Preferences.PreferredCategory,
                    ItemsPerPage = appState.Preferences.ItemsPerPage
                },
                IsLoading = appState.IsLoading,
                ErrorMessage = appState.ErrorMessage,
                LastAction = appState.LastAction
            };
        }
    }
}
