using ECommerceAnon.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerceAnon.Services
{
    public class ProductViewStats
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int ViewCount { get; set; }
        public DateTime LastViewed { get; set; }
        public bool IsFromCache { get; set; }
        public double LoadTimeMs { get; set; }
    }

    public interface IViewCounterService
    {
        Task<ProductViewStats> IncrementViewAsync(int productId);
        Task<List<ProductViewStats>> GetTopViewedProductsAsync(int count = 10);
        Dictionary<string, object> GetCacheStatistics();
    }

    public class ViewCounterService : IViewCounterService
    {
        private readonly ICacheService _cache;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ViewCounterService> _logger;
        
        private static int _totalCacheHits = 0;
        private static int _totalCacheMisses = 0;
        private static int _totalDbQueries = 0;

        public ViewCounterService(ICacheService cache, ApplicationDbContext context, ILogger<ViewCounterService> logger)
        {
            _cache = cache;
            _context = context;
            _logger = logger;
        }

        public async Task<ProductViewStats> IncrementViewAsync(int productId)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var cacheKey = $"ViewCount_{productId}";

            var stats = _cache.Get<ProductViewStats>(cacheKey);

            if (stats == null)
            {
                // Cache MISS
                _totalCacheMisses++;
                _totalDbQueries++;
                
                var product = await _context.Products.FindAsync(productId);
                
                stats = new ProductViewStats
                {
                    ProductId = productId,
                    ProductName = product?.Name ?? "Produit inconnu",
                    ViewCount = 0,
                    LastViewed = DateTime.Now,
                    IsFromCache = false
                };

                _logger.LogWarning("❌ Cache MISS pour Produit #{ProductId} - Chargement depuis DB", productId);
            }
            else
            {
                // Cache HIT
                _totalCacheHits++;
                stats.IsFromCache = true;
                _logger.LogInformation("✅ Cache HIT pour Produit #{ProductId} - {ViewCount} vues", productId, stats.ViewCount);
            }

            stats.ViewCount++;
            stats.LastViewed = DateTime.Now;
            stopwatch.Stop();
            stats.LoadTimeMs = stopwatch.Elapsed.TotalMilliseconds;

            // Mettre en cache pour 1 heure
            _cache.Set(cacheKey, stats, TimeSpan.FromHours(1), TimeSpan.FromMinutes(15));

            // Invalider le top viewed
            _cache.Remove("TopViewedProducts");

            return stats;
        }

        public async Task<List<ProductViewStats>> GetTopViewedProductsAsync(int count = 10)
        {
            var topViewed = _cache.Get<List<ProductViewStats>>("TopViewedProducts");

            if (topViewed == null)
            {
                _totalDbQueries++;
                topViewed = new List<ProductViewStats>();
                
                var products = await _context.Products.Take(20).ToListAsync();
                
                foreach (var product in products)
                {
                    var cacheKey = $"ViewCount_{product.ProductId}";
                    var stats = _cache.Get<ProductViewStats>(cacheKey);
                    
                    if (stats != null && stats.ViewCount > 0)
                    {
                        topViewed.Add(stats);
                    }
                }

                topViewed = topViewed.OrderByDescending(s => s.ViewCount).Take(count).ToList();
                _cache.Set("TopViewedProducts", topViewed, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(2));
            }

            return topViewed;
        }

        public Dictionary<string, object> GetCacheStatistics()
        {
            var total = _totalCacheHits + _totalCacheMisses;
            var hitRate = total > 0 ? (_totalCacheHits * 100.0 / total) : 0;

            return new Dictionary<string, object>
            {
                { "TotalRequests", total },
                { "CacheHits", _totalCacheHits },
                { "CacheMisses", _totalCacheMisses },
                { "HitRate", $"{hitRate:F1}%" },
                { "DbQueries", _totalDbQueries },
                { "QueriesSaved", _totalCacheHits }
            };
        }
    }
}