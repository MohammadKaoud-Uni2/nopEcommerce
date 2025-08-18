using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Payments.PayTabs.Infrastructure
{
    public partial class RouteProvider : IRouteProvider
    {
        public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
        {
            endpointRouteBuilder.MapControllerRoute(
                name: "PaymentPayTabs.Configure",
                pattern: "Admin/PaymentPayTabs/Configure",
                defaults: new { controller = "PaymentPayTabs", action = "Configure" });

            endpointRouteBuilder.MapControllerRoute(
                name: "PaymentPayTabs.PaymentCallback",
                pattern: "Plugins/ReturnPaytabs/PaymentCallback",
                defaults: new { controller = "PaymentPayTabs", action = "PaymentCallback" });

            endpointRouteBuilder.MapControllerRoute(
                name: "PaymentPayTabs.PaymentReturn",
                pattern: "Plugins/ReturnPaytabs/PaymentReturn",
                defaults: new { controller = "PaymentPayTabs", action = "PaymentReturn" });

            endpointRouteBuilder.MapControllerRoute(
                name: "PaymentPayTabs.PayNow",
                pattern: "Plugins/ReturnPaytabs/PayNow",
                defaults: new { controller = "ReturnPaytabs", action = "PayNow" });
        }

        public int Priority => 0;
    }
}