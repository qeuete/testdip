using APISportFoodStore.Models;
using Microsoft.AspNetCore.Authorization;
using APISportFoodStore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis;
using WebAppSportFoodStore.Models;

namespace WebAppSportFoodStore.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class ManagerController : Controller
    {
        private readonly HttpClient _httpClient;
        private readonly    IEmailSender _emailSender; 

        public ManagerController(IHttpClientFactory httpClientFactory, IEmailSender emailSender)
        {
            _httpClient = httpClientFactory.CreateClient("Api");
            _emailSender = emailSender;
        }


        public async Task<IActionResult> Manager()
        {
            var allOrders = await _httpClient.GetFromJsonAsync<List<Order>>("Orders") ?? new();
            var users = await _httpClient.GetFromJsonAsync<List<User>>("Users") ?? new();
            var statuses = await _httpClient.GetFromJsonAsync<List<OrderStatus>>("OrderStatus") ?? new();


            var filteredOrders = allOrders
                .Where(o => o.OrderStatusId == 1)
                .ToList();


            var allCouriers = users.Where(u => u.RoleId == 4).ToList();

            var freeCouriers = allCouriers.Where(courier =>
            {
                var courierOrders = allOrders.Where(o => o.CourierId == courier.IdUser).ToList();

                return !courierOrders.Any() || courierOrders.All(o => o.OrderStatusId == 6);
            }).ToList();

            ViewBag.Couriers = freeCouriers; 
            ViewBag.Users = users;
            ViewBag.Statuses = statuses;

            return View(filteredOrders);
        }

        [HttpPost]
        public async Task<IActionResult> AssignCourier(int orderId, int courierId)
        {
            var order = await _httpClient.GetFromJsonAsync<Order>($"Orders/{orderId}");
            string deliveryAddress = "Адрес не указан";

            if (order.AddressId != null)
            {
                var addressObj = await _httpClient.GetFromJsonAsync<UserAddress>($"UserAddresses/{order.AddressId}");

                if (addressObj != null)
                {
                    deliveryAddress = $"{addressObj.City}, {addressObj.Street}, д. {addressObj.House}, кв. {addressObj.Apartament}";
                }
            }
            if (order == null) return NotFound("Заказ не найден");

            var courier = await _httpClient.GetFromJsonAsync<User>($"Users/{courierId}");
            if (courier == null || string.IsNullOrEmpty(courier.RealEmail))
                return BadRequest("У курьера не указан Email или курьер не найден");

            var response = await _httpClient.PatchAsJsonAsync($"Orders/assign/{orderId}", courierId);

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    await _emailSender.SendCourierAssignmentAsync(courier.RealEmail, courier.Name, order, deliveryAddress);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка отправки почты: {ex.Message}");
                }

                return Ok();
            }

            var errorDetails = await response.Content.ReadAsStringAsync();
            return BadRequest($"Ошибка на стороне API: {errorDetails}");
        }
        public async Task<IActionResult> Statistics()
        {
            var orders = await _httpClient.GetFromJsonAsync<List<Order>>("Orders") ?? new();
            var users = await _httpClient.GetFromJsonAsync<List<User>>("Users") ?? new();
            var statuses = await _httpClient.GetFromJsonAsync<List<OrderStatus>>("OrderStatus") ?? new();

            var total = orders.Count;
            var completed = orders.Count(o => o.OrderStatusId == 7);
            var inProgress = orders.Count(o => o.OrderStatusId == 2 || o.OrderStatusId == 5 || o.OrderStatusId == 6);
            var newOrders = orders.Count(o => o.OrderStatusId == 1 );

            var couriers = users.Where(u => u.RoleId == 4).ToList();

            var courierNames = new List<string>();
            var courierCompleted = new List<int>();

            foreach (var c in couriers)
            {
                courierNames.Add(c.Name);

                courierCompleted.Add(
                    orders.Count(o => o.CourierId == c.IdUser && o.OrderStatusId == 6)
                );
            }

            var statusLabels = new List<string>();
            var statusCounts = new List<int>();

            foreach (var s in statuses)
            {
                statusLabels.Add(s.Name);
                statusCounts.Add(orders.Count(o => o.OrderStatusId == s.IdOrderStatus));
            }

            var vm = new ManagerStatsVm
            {
                TotalOrders = total,
                CompletedOrders = completed,
                InProgressOrders = inProgress,
                NewOrders = newOrders,
                CourierNames = courierNames,
                CourierCompletedOrders = courierCompleted,
                StatusLabels = statusLabels,
                StatusCounts = statusCounts
            };

            return View(vm);
        }
    }
    
}
