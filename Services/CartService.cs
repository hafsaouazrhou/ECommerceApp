using ECommerceAnon.Data;
using ECommerceAnon.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceAnon.Services
{
    public interface ICartService
    {
        Task<Cart> GetOrCreateCartAsync(string sessionId);
        Task<CartItem?> AddToCartAsync(string sessionId, int productId, int quantity = 1);
        Task<bool> UpdateCartItemAsync(string sessionId, int cartItemId, int quantity);
        Task<bool> RemoveFromCartAsync(string sessionId, int cartItemId);
        Task<bool> ClearCartAsync(string sessionId);
        Task<int> GetCartItemCountAsync(string sessionId);
        Task<decimal> GetCartTotalAsync(string sessionId);
    }

    public class CartService : ICartService
    {
        private readonly ApplicationDbContext _context;
        private readonly ICacheService _cache;
        private readonly ILogger<CartService> _logger;

        public CartService(ApplicationDbContext context, ICacheService cache, ILogger<CartService> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        public async Task<Cart> GetOrCreateCartAsync(string sessionId)
        {
            // Essayer de récupérer du cache
            var cacheKey = CacheKeys.Cart(sessionId);
            var cachedCart = _cache.Get<Cart>(cacheKey);

            if (cachedCart != null)
            {
                _logger.LogDebug("Panier récupéré du cache pour session: {SessionId}", sessionId);
                return cachedCart;
            }

            // Sinon, récupérer de la DB
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .ThenInclude(p => p!.Category)
                .FirstOrDefaultAsync(c => c.SessionId == sessionId);

            if (cart == null)
            {
                cart = new Cart { SessionId = sessionId };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Nouveau panier créé pour session: {SessionId}", sessionId);
            }

            // Mettre en cache
            _cache.Set(cacheKey, cart, CacheExpiration.Cart_Absolute, CacheExpiration.Cart_Sliding);

            return cart;
        }

        public async Task<CartItem?> AddToCartAsync(string sessionId, int productId, int quantity = 1)
        {
            var cart = await GetOrCreateCartAsync(sessionId);
            var product = await _context.Products.FindAsync(productId);

            if (product == null || product.Stock < quantity)
            {
                _logger.LogWarning("Produit {ProductId} indisponible ou stock insuffisant", productId);
                return null;
            }

            var existingItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);

            if (existingItem != null)
            {
                if (product.Stock < existingItem.Quantity + quantity)
                {
                    _logger.LogWarning("Stock insuffisant pour produit {ProductId}", productId);
                    return null;
                }
                
                existingItem.Quantity += quantity;
                existingItem.Price = product.Price;
            }
            else
            {
                var cartItem = new CartItem
                {
                    CartId = cart.CartId,
                    ProductId = productId,
                    Quantity = quantity,
                    Price = product.Price
                };
                _context.CartItems.Add(cartItem);
            }

            cart.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            // Invalider le cache du panier
            InvalidateCartCache(sessionId);

            _logger.LogInformation("Produit {ProductId} ajouté au panier (Session: {SessionId})", productId, sessionId);

            return existingItem ?? cart.CartItems.Last();
        }

        public async Task<bool> UpdateCartItemAsync(string sessionId, int cartItemId, int quantity)
        {
            var cart = await GetOrCreateCartAsync(sessionId);
            var cartItem = cart.CartItems.FirstOrDefault(ci => ci.CartItemId == cartItemId);

            if (cartItem == null)
            {
                _logger.LogWarning("CartItem {CartItemId} introuvable", cartItemId);
                return false;
            }

            if (quantity <= 0)
            {
                return await RemoveFromCartAsync(sessionId, cartItemId);
            }

            var product = await _context.Products.FindAsync(cartItem.ProductId);
            if (product == null || product.Stock < quantity)
            {
                _logger.LogWarning("Stock insuffisant pour mise à jour CartItem {CartItemId}", cartItemId);
                return false;
            }

            cartItem.Quantity = quantity;
            cart.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            // Invalider le cache
            InvalidateCartCache(sessionId);

            _logger.LogInformation("CartItem {CartItemId} mis à jour (Quantité: {Quantity})", cartItemId, quantity);

            return true;
        }

        public async Task<bool> RemoveFromCartAsync(string sessionId, int cartItemId)
        {
            var cart = await GetOrCreateCartAsync(sessionId);
            var cartItem = cart.CartItems.FirstOrDefault(ci => ci.CartItemId == cartItemId);

            if (cartItem == null)
            {
                _logger.LogWarning("CartItem {CartItemId} introuvable pour suppression", cartItemId);
                return false;
            }

            _context.CartItems.Remove(cartItem);
            cart.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            // Invalider le cache
            InvalidateCartCache(sessionId);

            _logger.LogInformation("CartItem {CartItemId} supprimé du panier", cartItemId);

            return true;
        }

        public async Task<bool> ClearCartAsync(string sessionId)
        {
            var cart = await GetOrCreateCartAsync(sessionId);
            
            if (cart.CartItems.Any())
            {
                _context.CartItems.RemoveRange(cart.CartItems);
                cart.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();

                // Invalider le cache
                InvalidateCartCache(sessionId);

                _logger.LogInformation("Panier vidé pour session: {SessionId}", sessionId);
            }

            return true;
        }

        public async Task<int> GetCartItemCountAsync(string sessionId)
        {
            var cart = await GetOrCreateCartAsync(sessionId);
            return cart.TotalItems;
        }

        public async Task<decimal> GetCartTotalAsync(string sessionId)
        {
            var cart = await GetOrCreateCartAsync(sessionId);
            return cart.TotalAmount;
        }

        /// <summary>
        /// Invalide le cache du panier pour forcer un rechargement
        /// </summary>
        private void InvalidateCartCache(string sessionId)
        {
            var cacheKey = CacheKeys.Cart(sessionId);
            _cache.Remove(cacheKey);
            _logger.LogDebug("Cache invalidé pour le panier (Session: {SessionId})", sessionId);
        }
    }
}
