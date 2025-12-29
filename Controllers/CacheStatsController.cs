using Microsoft.AspNetCore.Mvc;
using ECommerceAnon.Services;

namespace ECommerceAnon.Controllers
{
    public class CacheStatsController : Controller
    {
        private readonly IViewCounterService _viewCounter;

        public CacheStatsController(IViewCounterService viewCounter)
        {
            _viewCounter = viewCounter;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var stats = _viewCounter.GetCacheStatistics();
            var topViewed = await _viewCounter.GetTopViewedProductsAsync(10);

            ViewBag.CacheStats = stats;
            ViewBag.TopViewedProducts = topViewed;

            return View();
        }
    }
}