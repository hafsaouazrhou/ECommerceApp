using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceAnon.Data;
using ECommerceAnon.Services;

namespace ECommerceAnon.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ICartService _cartService;
        private readonly ICacheService _cache;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ICartService cartService, 
            ICacheService cache, ILogger<HomeController> logger)
        {
            _context = context;
            _cartService = cartService;
            _cache = cache;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var sessionId = HttpContext.Session.GetString("SessionId");
            if (string.IsNullOrEmpty(sessionId))
            {
                sessionId = Guid.NewGuid().ToString();
                HttpContext.Session.SetString("SessionId", sessionId);
            }

            // Récupérer les catégories avec cache
            var categories = _cache.Get<List<ECommerceAnon.Models.Category>>(CacheKeys.AllCategories);
            if (categories == null)
            {
                _logger.LogInformation("Chargement des catégories depuis la DB");
                categories = await _context.Categories
                    .Include(c => c.Products)
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.Name)
                    .ToListAsync();

                _cache.Set(CacheKeys.AllCategories, categories, 
                    CacheExpiration.Categories_Absolute, 
                    CacheExpiration.Categories_Sliding);
            }

            // Récupérer les produits featured avec cache
            var featuredProducts = _cache.Get<List<ECommerceAnon.Models.Product>>(CacheKeys.FeaturedProducts);
            if (featuredProducts == null)
            {
                _logger.LogInformation("Chargement des produits featured depuis la DB");
                featuredProducts = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.IsFeatured && p.Stock > 0)
                    .Take(8)
                    .ToListAsync();

                _cache.Set(CacheKeys.FeaturedProducts, featuredProducts, 
                    CacheExpiration.Products_Absolute, 
                    CacheExpiration.Products_Sliding);
            }

            // Récupérer les nouveautés avec cache
            var newArrivals = _cache.Get<List<ECommerceAnon.Models.Product>>(CacheKeys.NewArrivals);
            if (newArrivals == null)
            {
                _logger.LogInformation("Chargement des nouveautés depuis la DB");
                newArrivals = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.IsNewArrival && p.Stock > 0)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(12)
                    .ToListAsync();

                _cache.Set(CacheKeys.NewArrivals, newArrivals, 
                    CacheExpiration.Products_Absolute, 
                    CacheExpiration.Products_Sliding);
            }

            // Récupérer les best sellers avec cache
            var bestSellers = _cache.Get<List<ECommerceAnon.Models.Product>>(CacheKeys.BestSellers);
            if (bestSellers == null)
            {
                _logger.LogInformation("Chargement des best sellers depuis la DB");
                bestSellers = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.IsBestSeller && p.Stock > 0)
                    .OrderByDescending(p => p.ReviewCount)
                    .Take(8)
                    .ToListAsync();

                _cache.Set(CacheKeys.BestSellers, bestSellers, 
                    CacheExpiration.Products_Absolute, 
                    CacheExpiration.Products_Sliding);
            }

            var cartCount = await _cartService.GetCartItemCountAsync(sessionId);
            ViewBag.CartCount = cartCount;
            ViewBag.Categories = categories;
            ViewBag.FeaturedProducts = featuredProducts;
            ViewBag.NewArrivals = newArrivals;
            ViewBag.BestSellers = bestSellers;

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return RedirectToAction("Index");
            }

            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.Name.Contains(query) || (p.Description != null && p.Description.Contains(query)))
                .ToListAsync();

            ViewBag.SearchQuery = query;
            ViewBag.Categories = await _context.Categories.Where(c => c.IsActive).ToListAsync();

            return View("SearchResults", products);
        }

        [HttpGet]
        public async Task<IActionResult> Category(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            // Cache des produits par catégorie
            var cacheKey = CacheKeys.ProductsByCategory(id);
            var products = _cache.Get<List<ECommerceAnon.Models.Product>>(cacheKey);

            if (products == null)
            {
                _logger.LogInformation("Chargement des produits pour catégorie {CategoryId} depuis la DB", id);
                products = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.CategoryId == id && p.Stock > 0)
                    .ToListAsync();

                _cache.Set(cacheKey, products, 
                    CacheExpiration.ProductsByCategory_Absolute, 
                    CacheExpiration.ProductsByCategory_Sliding);
            }

            ViewBag.Category = category;
            ViewBag.Categories = await _context.Categories.Where(c => c.IsActive).ToListAsync();

            return View("Category", products);
        }
    }
}
