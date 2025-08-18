using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nop.Core;

namespace Nop.Plugin.Payments.PayTabs
{
    public class PayTabsDefault
    {
        /// <summary>
        /// Gets the plugin system name
        /// </summary>
        public static string SystemName => "Payments.PayTabs";

        /// <summary>
        /// Gets the user agent used to request third-party services
        /// </summary>
        public static string UserAgent => $"nopCommerce-{NopVersion.CURRENT_VERSION}";

        /// <summary>
        /// Gets the configuration route name
        /// </summary>
        public static string ConfigurationRouteName => "Plugin.Payments.PayTabs.Configure";

        /// <summary>
        /// Gets the webhook route name
        /// </summary>
        public static string WebhookRouteName => "Plugin.Payments.PayTabs.Webhook";

        /// <summary>
        /// Gets the webhook route name
        /// </summary>
        public static string ErrorRouteName => "Plugin.Payments.PayTabs.Error";

        /// <summary>
        /// Gets the one page checkout route name
        /// </summary>
        public static string OnePageCheckoutRouteName => "CheckoutOnePage";

        /// <summary>
        /// Gets the shopping cart route name
        /// </summary>
        public static string ShoppingCartRouteName => "ShoppingCart";

        /// <summary>
        /// Gets the session key to get process payment request
        /// </summary>
        public static string PaymentRequestSessionKey => "OrderPaymentInfo";

        /// <summary>
        /// Gets the base URL of onboarding services
        /// </summary>
        public static string ServiceUrl => "https://api-sandbox.paytabs.com/";

        /// <summary>
        /// Gets a period (in seconds) before the request times out
        /// </summary>
        public static int RequestTimeout => 200;

        /// <summary>
        /// Gets webhook url
        /// </summary>
        public static Dictionary<string, string> MerchantUrls => new()
        {
            { "Success","PayTabsWebhook/Success"},
            { "Failure","PayTabsWebhook/Failure"},
            { "Cancel","PayTabsWebhook/Cancel"},
            { "Notification","PayTabsWebhook/Notification"},
        };
    }
}
