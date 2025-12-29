using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceAnon.Services;
using ECommerceAnon.Data;

namespace ECommerceAnon.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly ICartService _cartService;
        private readonly ApplicationDbContext _context;

        public CheckoutController(ICartService cartService, ApplicationDbContext context)
        {
            _cartService = cartService;
            _context = context;
        }

        private string GetSessionId()
        {
            var sessionId = HttpContext.Session.GetString("SessionId");
            if (string.IsNullOrEmpty(sessionId))
            {
                sessionId = Guid.NewGuid().ToString();
                HttpContext.Session.SetString("SessionId", sessionId);
            }
            return sessionId;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var sessionId = GetSessionId();
            var cart = await _cartService.GetOrCreateCartAsync(sessionId);

            if (!cart.CartItems.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            ViewBag.Categories = await _context.Categories.Where(c => c.IsActive).ToListAsync();
            ViewBag.CartCount = cart.TotalItems;

            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> PlaceOrder([FromForm] string fullName, [FromForm] string email, 
            [FromForm] string address, [FromForm] string city, [FromForm] string zipCode, [FromForm] string phone)
        {
            var sessionId = GetSessionId();
            var cart = await _cartService.GetOrCreateCartAsync(sessionId);

            if (!cart.CartItems.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            // TODO: Ici vous pouvez sauvegarder la commande dans une table Orders
            // Pour le moment, on vide juste le panier

            await _cartService.ClearCartAsync(sessionId);

            TempData["OrderSuccess"] = "Your order has been placed successfully!";
            return RedirectToAction("Success");
        }

        [HttpGet]
        public IActionResult Success()
        {
            ViewBag.Categories = _context.Categories.Where(c => c.IsActive).ToList();
            return View();
        }
    }
}
