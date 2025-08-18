using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.PayTabs.Models
{
    public record ConfigurationModel : BaseNopModel
    {
        [NopResourceDisplayName("Plugins.Payments.PayTabs.Fields.ServerKey")]
        [DataType(DataType.Password)]
        public string ServerKey { get; set; }

        [NopResourceDisplayName("Plugins.Payments.PayTabs.Fields.ClientKey")]
        public string ClientKey { get; set; }

        [NopResourceDisplayName("Plugins.Payments.PayTabs.Fields.ProfileId")]
        public string ProfileId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.PayTabs.Fields.Region")]
        public int RegionId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.PayTabs.Fields.UseSandbox")]
        public bool UseSandbox { get; set; }

        [NopResourceDisplayName("Plugins.Payments.PayTabs.Fields.AdditionalFee")]
        public decimal AdditionalFee { get; set; }

        [NopResourceDisplayName("Plugins.Payments.PayTabs.Fields.AdditionalFeePercentage")]
        public bool AdditionalFeePercentage { get; set; }
    }
}