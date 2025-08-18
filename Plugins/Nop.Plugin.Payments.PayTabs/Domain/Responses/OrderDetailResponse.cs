using Newtonsoft.Json;

namespace Nop.Plugin.Payments.PayTabs.Domain.Responses
{
    public class OrderDetailResponse
    {
        [JsonProperty("cart_id")]
        public string CartId { get; set; }

        [JsonProperty("cart_amount")]
        public decimal CartAmount { get; set; }

        [JsonProperty("cart_currency")]
        public string CartCurrency { get; set; }

        [JsonProperty("customer_details")]
        public CustomerDetailResponse CustomerDetail { get; set; }
    }
}
