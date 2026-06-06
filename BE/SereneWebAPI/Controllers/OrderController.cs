using BusinessObjects.Models;
using BusinessObjects.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SereneWebAPI.ViewModels;
using Services.Interfaces;
using System.Security.Claims;

namespace SereneWebAPI.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    public class OrderController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IOrderService _orderService;
        private readonly IFitFeedbackService _fitFeedbackService;

        public OrderController(
            ICartService cartService,
            IOrderService orderService,
            IFitFeedbackService fitFeedbackService)
        {
            _cartService = cartService;
            _orderService = orderService;
            _fitFeedbackService = fitFeedbackService;
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cartResult = await _cartService.GetCartByUserIdAsync(GetCurrentUserId());
            if (cartResult.Data == null || !cartResult.Data.CartItems.Any())
            {
                TempData["ErrorMessage"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            PopulateCheckoutSummary(cartResult.Data);
            return View(new CheckoutViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var userId = GetCurrentUserId();
            var cartResult = await _cartService.GetCartByUserIdAsync(userId);
            var cart = cartResult.Data;

            if (cart == null || !cart.CartItems.Any())
            {
                TempData["ErrorMessage"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            if (!ModelState.IsValid)
            {
                PopulateCheckoutSummary(cart);
                return View(model);
            }

            var order = new Order
            {
                ReceiverName = model.ReceiverName,
                ReceiverPhone = model.ReceiverPhone,
                ShippingAddress = model.ShippingAddress,
                PaymentMethod = model.PaymentMethod,
                Note = model.Note
            };

            var result = await _orderService.CheckoutAsync(userId, order, model.CouponCode);
            if (!result.Success || result.Data == null)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                PopulateCheckoutSummary(cart);
                return View(model);
            }

            TempData["SuccessMessage"] = "Order placed successfully.";

            if (result.Data.PaymentMethod == PaymentMethod.VNPay)
                return RedirectToAction("PayWithVnPay", "Payment", new { id = result.Data.OrderId });

            return RedirectToAction(nameof(Details), new { id = result.Data.OrderId });
        }

        [HttpGet]
        public async Task<IActionResult> MyOrders()
        {
            var result = await _orderService.GetUserOrdersAsync(GetCurrentUserId());
            return View(result.Data ?? new List<Order>());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _orderService.GetOrderByIdAsync(id, GetCurrentUserId());
            if (!result.Success || result.Data == null)
                return NotFound();

            ViewBag.FitFeedbacks = (await _fitFeedbackService.GetForOrderAsync(GetCurrentUserId(), id)).Data ?? new List<FitFeedback>();
            return View(result.Data);
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }

        private void PopulateCheckoutSummary(Cart cart)
        {
            ViewData["CartSubTotal"] = cart.CartItems.Sum(item => item.UnitPrice * item.Quantity);
            ViewData["CartItemCount"] = cart.CartItems.Sum(item => item.Quantity);
        }
    }
}
