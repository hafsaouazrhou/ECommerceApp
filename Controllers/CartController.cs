using Microsoft.AspNetCore.Mvc;
using ECommerceAnon.Services;
using ECommerceAnon.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerceAnon.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly ApplicationDbContext _context;

        public CartController(ICartService cartService, ApplicationDbContext context)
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
            
            ViewBag.Categories = await _context.Categories.Where(c => c.IsActive).ToListAsync();
            ViewBag.CartCount = cart.TotalItems;
            
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            var sessionId = GetSessionId();
            var cartItem = await _cartService.AddToCartAsync(sessionId, request.ProductId, request.Quantity);

            if (cartItem == null)
            {
                return Json(new { success = false, message = "Product not available or insufficient stock" });
            }

            var cartCount = await _cartService.GetCartItemCountAsync(sessionId);
            var cartTotal = await _cartService.GetCartTotalAsync(sessionId);

            return Json(new 
            { 
                success = true, 
                message = "Product added to cart successfully",
                cartCount = cartCount,
                cartTotal = cartTotal
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity([FromBody] UpdateQuantityRequest request)
        {
            var sessionId = GetSessionId();
            var success = await _cartService.UpdateCartItemAsync(sessionId, request.CartItemId, request.Quantity);

            if (!success)
            {
                return Json(new { success = false, message = "Unable to update cart item" });
            }

            var cartCount = await _cartService.GetCartItemCountAsync(sessionId);
            var cartTotal = await _cartService.GetCartTotalAsync(sessionId);

            return Json(new 
            { 
                success = true,
                cartCount = cartCount,
                cartTotal = cartTotal
            });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveFromCart([FromBody] RemoveFromCartRequest request)
        {
            var sessionId = GetSessionId();
            var success = await _cartService.RemoveFromCartAsync(sessionId, request.CartItemId);

            if (!success)
            {
                return Json(new { success = false, message = "Unable to remove item from cart" });
            }

            var cartCount = await _cartService.GetCartItemCountAsync(sessionId);
            var cartTotal = await _cartService.GetCartTotalAsync(sessionId);

            return Json(new 
            { 
                success = true,
                cartCount = cartCount,
                cartTotal = cartTotal
            });
        }

        [HttpPost]
        public async Task<IActionResult> ClearCart()
        {
            var sessionId = GetSessionId();
            var success = await _cartService.ClearCartAsync(sessionId);

            return Json(new { success = success });
        }
    }

    public class AddToCartRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public class UpdateQuantityRequest
    {
        public int CartItemId { get; set; }
        public int Quantity { get; set; }
    }

    public class RemoveFromCartRequest
    {
        public int CartItemId { get; set; }
    }
}
