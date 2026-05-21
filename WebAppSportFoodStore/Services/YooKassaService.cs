using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WebAppSportFoodStore.Services
{
    public class YooKassaPaymentRequest
    {
        [JsonPropertyName("amount")]
        public YooKassaAmount Amount { get; set; } = null!;

        [JsonPropertyName("confirmation")]
        public YooKassaConfirmation Confirmation { get; set; } = null!;

        [JsonPropertyName("capture")]
        public bool Capture { get; set; } = true;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("metadata")]
        public Dictionary<string, object> Metadata { get; set; } = new();
    }

    public class YooKassaAmount
    {
        [JsonPropertyName("value")]
        public string Value { get; set; } = null!;

        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "RUB";
    }

    public class YooKassaConfirmation
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "redirect";

        [JsonPropertyName("return_url")]
        public string ReturnUrl { get; set; } = null!;
    }

    public class YooKassaPaymentResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("confirmation")]
        public YooKassaConfirmationResponse? Confirmation { get; set; }
    }

    public class YooKassaConfirmationResponse
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("confirmation_url")]
        public string ConfirmationUrl { get; set; } = string.Empty;
    }

    public interface IYooKassaService
    {
        Task<YooKassaPaymentResponse?> CreatePaymentAsync(
            decimal amount,
            int orderId,
            string returnUrl,
            string description);
    }

    public class YooKassaService : IYooKassaService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private const string ApiUrl = "https://api.yookassa.ru/v3/payments";

        public YooKassaService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<YooKassaPaymentResponse?> CreatePaymentAsync(
            decimal amount,
            int orderId,
            string returnUrl,
            string description)
        {
            var shopId = _configuration["YooKassa:ShopId"]
                ?? throw new InvalidOperationException("YooKassa:ShopId not configured");
            var secretKey = _configuration["YooKassa:SecretKey"]
                ?? throw new InvalidOperationException("YooKassa:SecretKey not configured");

            var request = new YooKassaPaymentRequest
            {
                Amount = new YooKassaAmount
                {
                    Value = amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    Currency = "RUB"
                },
                Confirmation = new YooKassaConfirmation
                {
                    Type = "redirect",
                    ReturnUrl = returnUrl
                },
                Capture = true,
                Description = description,
                Metadata = new Dictionary<string, object> { ["order_id"] = orderId }
            };

            var client = _httpClientFactory.CreateClient();

            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{shopId}:{secretKey}"));
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);

            // Idempotence-Key предотвращает создание дублей при повторных запросах
            client.DefaultRequestHeaders.Add("Idempotence-Key", Guid.NewGuid().ToString());

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync(ApiUrl, content);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<YooKassaPaymentResponse>(responseJson);
        }
    }
}