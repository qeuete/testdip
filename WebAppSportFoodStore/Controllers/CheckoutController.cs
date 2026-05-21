using APISportFoodStore.Logging;
using APISportFoodStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System.Security.Claims;
using WebAppSportFoodStore.Services;
using static APISportFoodStore.Controllers.UserCardsController;
using AppLogger = APISportFoodStore.Logging.ILogger;

namespace WebAppSportFoodStore.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly HttpClient _http;
        private readonly AppLogger _logger;
        private readonly IYooKassaService _yooKassaService;

        public CheckoutController(IHttpClientFactory factory, AppLogger logger, IYooKassaService yooKassaService)
        {
            _http = factory.CreateClient("Api");
            _logger = logger;
            _yooKassaService = yooKassaService;
        }

        private int? GetUid()
        {
            var s = User.FindFirst("UserId")?.Value
                  ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(s, out var uid) ? uid : null;
        }

        private User GetCurrentUser()
        {
            var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int.TryParse(idStr, out var id);
            return new User { IdUser = id, Name = User.Identity?.Name };
        }

        [HttpGet]
        public async Task<IActionResult> Check()
        {
            var log = _logger.GetForSession(HttpContext, GetCurrentUser());
            var uid = GetUid();
            if (uid is null) return RedirectToAction("Authorization", "Account");

            var carts = await _http.GetFromJsonAsync<List<Cart>>("Carts") ?? new();
            var userCart = carts.Where(c => c.UserId == uid).ToList();

            if (userCart.Count == 0)
            {
                TempData["CartError"] = "Корзина пуста.";
                return RedirectToAction("Cart", "Cart");
            }

            var products = await _http.GetFromJsonAsync<List<Product>>("Products") ?? new();
            var addresses = await _http.GetFromJsonAsync<List<UserAddress>>($"UserAddresses?userId={uid}") ?? new();
            var slots = await _http.GetFromJsonAsync<List<DeliveryTimeSlot>>("DeliveryTimeSlots") ?? new();

            addresses = addresses.Where(a => !a.Deleted && a.UserId == uid).ToList();

            decimal total = 0;
            var checkoutLines = userCart.Select(c =>
            {
                var p = products.FirstOrDefault(x => x.IdProduct == c.ProductId);
                var subtotal = (p?.Price ?? 0) * c.Quantity;
                total += subtotal;
                return new CheckoutLine
                {
                    CartId = c.IdCart ?? 0,
                    ProductId = c.ProductId,
                    Name = p?.Name ?? $"Товар #{c.ProductId}",
                    Price = p?.Price ?? 0,
                    Quantity = c.Quantity,
                    Subtotal = subtotal
                };
            }).ToList();

            var minDeliveryDate = DateOnly.FromDateTime(DateTime.Now.AddDays(1));

            var vm = new CheckoutVm
            {
                UserId = uid.Value,
                Lines = checkoutLines,
                Addresses = addresses,
                Slots = slots,
                Total = total,
                MinDeliveryDate = minDeliveryDate,
                DefaultDeliveryDate = minDeliveryDate
            };

            log.Information("Открыта страница оформления заказа. UserId={UserId}, Items={Count}, Total={Total}",
                uid, vm.Lines.Count, vm.Total);

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Place(PlaceOrderDto dto)
        {
            var log = _logger.GetForSession(HttpContext, GetCurrentUser());
            var uid = GetUid();
            if (uid is null) return RedirectToAction("Authorization", "Account");

            if (dto.DeliverySlotId <= 0 || dto.AddressId <= 0)
            {
                TempData["OrderError"] = "Заполните все поля доставки.";
                return RedirectToAction(nameof(Check));
            }

            var carts = await _http.GetFromJsonAsync<List<Cart>>("Carts") ?? new();
            var products = await _http.GetFromJsonAsync<List<Product>>("Products") ?? new();
            var userCart = carts.Where(c => c.UserId == uid).ToList();

            if (userCart.Count == 0) return RedirectToAction("Cart", "Cart");

            decimal total = 0m;
            var orderItems = new List<OrderItemDto>();
            var productUpdates = new Dictionary<int, int>();

            foreach (var line in userCart)
            {
                var p = products.FirstOrDefault(x => x.IdProduct == line.ProductId);
                if (p == null || p.Quantity < line.Quantity)
                {
                    TempData["OrderError"] = $"Товар '{p?.Name ?? "не найден"}' отсутствует в нужном количестве.";
                    return RedirectToAction(nameof(Check));
                }

                total += p.Price * line.Quantity;
                orderItems.Add(new OrderItemDto { ProductId = p.IdProduct ?? 0, Quantity = line.Quantity, Price = p.Price });
                productUpdates[p.IdProduct ?? 0] = line.Quantity;
            }

            var orderCreate = new Order
            {
                UserId = uid.Value,
                OrderDate = DateTime.Now,
                TotalAmount = total,
                DeliveryDate = dto.DeliveryDate,
                DeliverySlotId = dto.DeliverySlotId,
                OrderStatusId = 1, // Ожидает оплаты
                AddressId = dto.AddressId
            };

            var createResp = await _http.PostAsJsonAsync("Orders", orderCreate);
            if (!createResp.IsSuccessStatusCode)
            {
                TempData["OrderError"] = "Не удалось сохранить заказ.";
                return RedirectToAction(nameof(Check));
            }

            var createdOrder = await createResp.Content.ReadFromJsonAsync<Order>();
            var orderId = createdOrder?.IdOrder ?? 0;

            foreach (var item in orderItems)
            {
                await _http.PostAsJsonAsync("OrderDetails", new OrderDetail { OrderId = orderId, ProductId = item.ProductId, Quantity = item.Quantity, Price = item.Price });
            }

            await _http.PostAsync($"Orders/send-notifications/{orderId}", null);

            // Списание остатков и очистка корзины (как в исходном коде)
            foreach (var update in productUpdates)
            {
                var product = products.First(p => p.IdProduct == update.Key);
                product.Quantity -= update.Value;
                product.IsAvailable = product.Quantity > 0;
                await _http.PutAsJsonAsync($"Products/{update.Key}", product);
            }

            foreach (var cartItem in userCart)
            {
                if (cartItem.IdCart.HasValue) await _http.DeleteAsync($"Carts/{cartItem.IdCart.Value}");
            }

            try
            {
                var returnUrl = Url.Action("Success", "Checkout", new { orderId = orderId }, Request.Scheme);
                var paymentResponse = await _yooKassaService.CreatePaymentAsync(total, orderId, returnUrl!, $"Оплата заказа №{orderId}");

                if (paymentResponse?.Confirmation?.ConfirmationUrl != null)
                {
                    TempData["OrderId"] = orderId.ToString();
                    TempData["OrderTotal"] = total.ToString("F2");
                    return Redirect(paymentResponse.Confirmation.ConfirmationUrl);
                }
                throw new Exception("URL оплаты не получен");
            }
            catch (Exception ex)
            {
                log.Error(ex, "Ошибка ЮKassa для заказа {OrderId}", orderId);
                TempData["OrderId"] = orderId.ToString();
                TempData["OrderTotal"] = total.ToString("F2");
                TempData["PaymentError"] = "Заказ оформлен, но оплата не удалась.";
                return RedirectToAction(nameof(Success));
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Success(int? orderId)
        {
            var finalOrderId = orderId ?? (int.TryParse(TempData["OrderId"]?.ToString(), out var id) ? id : 0);
            var totalStr = TempData["OrderTotal"] as string;
            decimal.TryParse(totalStr, out var total);

            return View(new OrderSuccessVm { OrderId = finalOrderId, Total = total });
        }
    }

    public class CheckoutVm
    {
        public int UserId { get; set; }
        public List<CheckoutLine> Lines { get; set; } = new();
        public List<UserAddress> Addresses { get; set; } = new();
        public List<DeliveryTimeSlot> Slots { get; set; } = new();
        public decimal Total { get; set; }
        public DateOnly MinDeliveryDate { get; set; }
        public DateOnly DefaultDeliveryDate { get; set; }
    }

    public class CheckoutLine
    {
        public int CartId { get; set; }
        public int ProductId { get; set; }
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class PlaceOrderDto
    {
        public int AddressId { get; set; }
        public int DeliverySlotId { get; set; }
        public DateOnly DeliveryDate { get; set; }

    }

    public class OrderDto
    {
        public int? IdOrder { get; set; }
        public int UserId { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public DateOnly DeliveryDate { get; set; }
        public int DeliverySlotId { get; set; }
        public int? OrderStatusId { get; set; }
    }

    public class OrderSuccessVm
    {
        public int OrderId { get; set; }
        public decimal Total { get; set; }
    }

    public class OrderItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }

    public class OrderDetailDto
    {
        public int? IdOrderDetail { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }
}