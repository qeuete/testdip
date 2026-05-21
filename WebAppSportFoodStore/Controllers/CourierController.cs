using APISportFoodStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System.Security.Claims;
using AppLogger = APISportFoodStore.Logging.ILogger;

namespace WebAppSportFoodStore.Courier.Controllers
{
    [Authorize(Roles = "Delivery")]
    public class CourierController : Controller
    {
        private readonly HttpClient _httpClient;

        public CourierController(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("Api");
        }

        public async Task<IActionResult> Courier()
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var orders = await _httpClient.GetFromJsonAsync<List<Order>>("Orders") ?? new();
            var users = await _httpClient.GetFromJsonAsync<List<User>>("Users") ?? new();
            var statuses = await _httpClient.GetFromJsonAsync<List<OrderStatus>>("OrderStatus") ?? new();


            orders = orders
                .Where(o => o.CourierId == currentUserId)
                .ToList();

            ViewBag.Users = users;
            ViewBag.Statuses = statuses;

            return View(orders);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int orderId, int statusId)
        {
            if (statusId != 5 && statusId != 6)
                return BadRequest("Недопустимый статус");

            var response = await _httpClient.PatchAsJsonAsync($"Orders/{orderId}/status", statusId);

            if (response.IsSuccessStatusCode)
            {
                if (statusId == 6)
                {
                    const int completedStatus = 7;
                    var autoResponse = await _httpClient.PatchAsJsonAsync($"Orders/{orderId}/status", completedStatus);

                 
                }

                return Ok();
            }

            var error = await response.Content.ReadAsStringAsync();
            return BadRequest($"Ошибка API: {error}");
        }
    }
}