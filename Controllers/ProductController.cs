using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceAnon.Data;
using ECommerceAnon.Services;

namespace ECommerceAnon.Controllers
{
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ICacheService _cache;
        private readonly IViewCounterService _viewCounter;
        private readonly ILogger<ProductController> _logger;

        public ProductController(
            ApplicationDbContext context, 
            ICacheService cache, 
            IViewCounterService viewCounter,
            ILogger<ProductController> logger)
        {
            _context = context;
            _cache = cache;
            _viewCounter = viewCounter;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            // 🎯 INCRÉMENTER LE COMPTEUR DE VUES (DÉMONSTRATION DU CACHE)
            var viewStats = await _viewCounter.IncrementViewAsync(id);

            // Essayer de récupérer du cache
            var cacheKey = CacheKeys.Product(id);
            var product = _cache.Get<ECommerceAnon.Models.Product>(cacheKey);

            if (product == null)
            {
                _logger.LogInformation("Chargement du produit {ProductId} depuis la DB", id);
                product = await _context.Products
                    .Include(p => p.Category)
                    .FirstOrDefaultAsync(p => p.ProductId == id);

                if (product == null)
                {
                    return NotFound();
                }

                _cache.Set(cacheKey, product, 
                    CacheExpiration.SingleProduct_Absolute, 
                    CacheExpiration.SingleProduct_Sliding);
            }

            var relatedProducts = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.CategoryId == product.CategoryId && p.ProductId != id && p.Stock > 0)
                .Take(4)
                .ToListAsync();

            // 📊 PASSER LES STATS DE VUES À LA VUE
            ViewBag.ViewStats = viewStats;
            ViewBag.RelatedProducts = relatedProducts;
            ViewBag.Categories = await _context.Categories.Where(c => c.IsActive).ToListAsync();

            return View(product);
        }
    }
}