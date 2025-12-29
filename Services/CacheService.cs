using Microsoft.Extensions.Caching.Memory;

namespace ECommerceAnon.Services
{
    /// <summary>
    /// Interface pour le service de cache centralisé
    /// </summary>
    public interface ICacheService
    {
        T? Get<T>(string key);
        void Set<T>(string key, T value, TimeSpan? absoluteExpiration = null, TimeSpan? slidingExpiration = null);
        void Remove(string key);
        void Clear();
        bool Exists(string key);
    }

    /// <summary>
    /// Service de cache utilisant IMemoryCache avec gestion avancée
    /// </summary>
    public class CacheService : ICacheService
    {
        private readonly IMemoryCache _cache;
        private readonly ILogger<CacheService> _logger;
        private readonly HashSet<string> _cacheKeys;

        public CacheService(IMemoryCache cache, ILogger<CacheService> logger)
        {
            _cache = cache;
            _logger = logger;
            _cacheKeys = new HashSet<string>();
        }

        /// <summary>
        /// Récupère une valeur du cache
        /// </summary>
        public T? Get<T>(string key)
        {
            try
            {
                if (_cache.TryGetValue(key, out T value))
                {
                    _logger.LogDebug("Cache HIT pour la clé: {Key}", key);
                    return value;
                }
                
                _logger.LogDebug("Cache MISS pour la clé: {Key}", key);
                return default;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du cache pour la clé: {Key}", key);
                return default;
            }
        }

        /// <summary>
        /// Stocke une valeur dans le cache avec expiration
        /// </summary>
        public void Set<T>(string key, T value, TimeSpan? absoluteExpiration = null, TimeSpan? slidingExpiration = null)
        {
            try
            {
                var options = new MemoryCacheEntryOptions();

                if (absoluteExpiration.HasValue)
                {
                    options.AbsoluteExpirationRelativeToNow = absoluteExpiration.Value;
                }

                if (slidingExpiration.HasValue)
                {
                    options.SlidingExpiration = slidingExpiration.Value;
                }

                // Si aucune expiration n'est définie, utiliser une valeur par défaut
                if (!absoluteExpiration.HasValue && !slidingExpiration.HasValue)
                {
                    options.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
                }

                _cache.Set(key, value, options);
                _cacheKeys.Add(key);
                
                _logger.LogDebug("Cache SET pour la clé: {Key} (Absolute: {Absolute}, Sliding: {Sliding})", 
                    key, absoluteExpiration, slidingExpiration);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise en cache pour la clé: {Key}", key);
            }
        }

        /// <summary>
        /// Supprime une entrée du cache
        /// </summary>
        public void Remove(string key)
        {
            try
            {
                _cache.Remove(key);
                _cacheKeys.Remove(key);
                _logger.LogDebug("Cache REMOVED pour la clé: {Key}", key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du cache pour la clé: {Key}", key);
            }
        }

        /// <summary>
        /// Vide tout le cache
        /// </summary>
        public void Clear()
        {
            try
            {
                foreach (var key in _cacheKeys.ToList())
                {
                    _cache.Remove(key);
                }
                _cacheKeys.Clear();
                _logger.LogInformation("Cache entièrement vidé");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du vidage complet du cache");
            }
        }

        /// <summary>
        /// Vérifie si une clé existe dans le cache
        /// </summary>
        public bool Exists(string key)
        {
            return _cache.TryGetValue(key, out _);
        }
    }

    /// <summary>
    /// Constantes pour les clés de cache
    /// </summary>
    public static class CacheKeys
    {
        public const string AllCategories = "AllCategories";
        public const string AllProducts = "AllProducts";
        public const string FeaturedProducts = "FeaturedProducts";
        public const string NewArrivals = "NewArrivals";
        public const string BestSellers = "BestSellers";
        
        public static string Product(int id) => $"Product_{id}";
        public static string ProductsByCategory(int categoryId) => $"ProductsByCategory_{categoryId}";
        public static string Cart(string sessionId) => $"Cart_{sessionId}";
        public static string Category(int id) => $"Category_{id}";
    }

    /// <summary>
    /// Configuration des durées d'expiration du cache
    /// </summary>
    public static class CacheExpiration
    {
        // Catégories (changent rarement)
        public static readonly TimeSpan Categories_Absolute = TimeSpan.FromHours(1);
        public static readonly TimeSpan Categories_Sliding = TimeSpan.FromMinutes(15);

        // Produits featured/bestsellers (changent moyennement)
        public static readonly TimeSpan Products_Absolute = TimeSpan.FromMinutes(30);
        public static readonly TimeSpan Products_Sliding = TimeSpan.FromMinutes(10);

        // Produit individuel
        public static readonly TimeSpan SingleProduct_Absolute = TimeSpan.FromMinutes(30);
        public static readonly TimeSpan SingleProduct_Sliding = TimeSpan.FromMinutes(10);

        // Panier (lié à la session)
        public static readonly TimeSpan Cart_Absolute = TimeSpan.FromMinutes(20);
        public static readonly TimeSpan Cart_Sliding = TimeSpan.FromMinutes(10);

        // Produits par catégorie
        public static readonly TimeSpan ProductsByCategory_Absolute = TimeSpan.FromMinutes(20);
        public static readonly TimeSpan ProductsByCategory_Sliding = TimeSpan.FromMinutes(10);
    }
}
