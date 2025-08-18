using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.PayTabs.Models
{
    public record PaymentInfoModel : BaseNopModel
    {
        public string RedirectUrl { get; set; }
        public string OrderGuid { get; set; }
        public int StoreId { get; set; }
        public int CustomerId { get; set; }
        public decimal OrderTotal { get; set; }
    }
}