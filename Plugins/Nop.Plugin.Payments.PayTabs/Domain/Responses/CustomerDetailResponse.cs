using Newtonsoft.Json;

namespace Nop.Plugin.Payments.PayTabs.Domain.Responses
{
    public class CustomerDetailResponse
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }
    }
}
