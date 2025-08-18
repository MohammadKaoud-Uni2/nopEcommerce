using Newtonsoft.Json;

namespace Nop.Plugin.Payments.PayTabs.Domain.Requests
{
    public class OrderDetailRequest
    {
        [JsonProperty("profile_id")]
        public string ProfileId { get; set; }

        [JsonProperty("tran_ref")]
        public string TranRef { get; set; }
    }
}
