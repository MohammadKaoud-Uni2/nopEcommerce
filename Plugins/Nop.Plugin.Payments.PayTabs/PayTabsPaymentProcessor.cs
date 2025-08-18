using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.PayTabs.Components;
using Nop.Plugin.Payments.PayTabs.Models;
using Nop.Plugin.Payments.PayTabs.Services;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Web.Framework;
using NUglify.Helpers;

namespace Nop.Plugin.Payments.PayTabs
{
    public class PayTabsPaymentProcessor : BasePlugin, IPaymentMethod
    {
        private readonly ISettingService _settingService;
        private readonly IPaymentService _paymentService;
        private readonly IOrderService _orderService;
        private readonly IAddressService _addressService;
        private readonly ICustomerService _customerService;
        private readonly ICountryService _countryService;
        private readonly ICurrencyService _currencyService;
        private readonly CurrencySettings _currencySettings;
        private readonly ILocalizationService _localizationService;
        private readonly IWebHelper _webHelper;
        private readonly PayTabsPaymentService _payTabsPaymentService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PayTabsPaymentProcessor(
            ISettingService settingService,
            IPaymentService paymentService,
            IOrderService orderService,
            ILocalizationService localizationService,
            IWebHelper webHelper,
            PayTabsPaymentService payTabsPaymentService,
            ICustomerService customerService,
            IAddressService addressService,
            ICountryService countryService,
            ICurrencyService currencyService,
            CurrencySettings currencySettings,
            IHttpContextAccessor httpContextAccessor)
        {
            _settingService = settingService;
            _paymentService = paymentService;
            _orderService = orderService;
            _localizationService = localizationService;
            _webHelper = webHelper;
            _payTabsPaymentService = payTabsPaymentService;
            _customerService = customerService;
            _addressService = addressService;
            _countryService = countryService;
            _currencyService = currencyService;
            _currencySettings = currencySettings;
            _httpContextAccessor = httpContextAccessor;
        }

        public bool SupportCapture => false;
        public bool SupportPartiallyRefund => false;
        public bool SupportRefund => false;
        public bool SupportVoid => false;
        public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;
        public PaymentMethodType PaymentMethodType => PaymentMethodType.Redirection;
        public bool SkipPaymentInfo => false;

        public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest processPaymentRequest)
        {
            return Task.FromResult(new ProcessPaymentResult());
        }

        public Task PostProcessPaymentAsync(PostProcessPaymentRequest postProcessPaymentRequest)
        {
            // Redirect to PayTabs payment page
            var customValues = DeserializeCustomValues(postProcessPaymentRequest.Order.CustomValuesXml);
            if (customValues.ContainsKey("PayTabsRedirectUrl"))
            {
                var redirectUrl = customValues["PayTabsRedirectUrl"]?.ToString();
                var httpContext = _httpContextAccessor?.HttpContext;
                if (!string.IsNullOrEmpty(redirectUrl) && httpContext != null)
                {
                    httpContext.Response.Redirect(redirectUrl,false);
                }
            }
            

            return Task.CompletedTask;
        }

        public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest)
        {
            return Task.FromResult(new CancelRecurringPaymentResult { Errors = new[] { "Recurring payment not supported" } });
        }

        public async Task<bool> CanRePostProcessPaymentAsync(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            // Allow re-processing if payment failed
            return order.PaymentStatus == PaymentStatus.Pending;
        }

        // Additional helper methods
        private string GetReturnUrl()
        {
            return $"https://webhook.site/bad26337-d193-456f-9209-efa197f03ce8";
        }

        private string GetCallbackUrl()
        {
            return $"https://webhook.site/bad26337-d193-456f-9209-efa197f03ce8";
        }

        private async Task<bool> IsConfigurationValid()
        {
            var settings = await _settingService.LoadSettingAsync<PayTabsPaymentSettings>();

            return !string.IsNullOrEmpty(settings.ServerKey) &&
                   !string.IsNullOrEmpty(settings.ClientKey) &&
                   !string.IsNullOrEmpty(settings.ProfileId) &&
                   settings.RegionId > 0;
        }

        public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest)
        {
            return Task.FromResult(new CapturePaymentResult { Errors = new[] { "Capture method not supported" } });
        }

        public Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart)
        {
            return Task.FromResult(decimal.Zero);
        }

        public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)
        {
            var request = new ProcessPaymentRequest();
            //request.CreditCardNumber = form.ContainsKey("CardNumber") ? form["CardNumber"].FirstOrDefault() : string.Empty;
            //request.CreditCardExpireMonth = form.ContainsKey("Month") ? int.Parse(form["Month"].FirstOrDefault()) : 0;
            //request.CreditCardExpireYear = form.ContainsKey("Year") ? int.Parse(form["Year"].FirstOrDefault()) : 0;
            //request.CreditCardCvv2 = form.ContainsKey("Cvv") ? form["Cvv"].FirstOrDefault() : string.Empty;
            return Task.FromResult(request);
        }

        public async Task<string> GetPaymentMethodDescriptionAsync()
        {
            return await _localizationService.GetResourceAsync("Plugins.Payments.PayTabs.PaymentMethodDescription");
        }

        public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart)
        {
            return Task.FromResult(false);
        }

        public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest)
        {
            return Task.FromResult(new ProcessPaymentResult { Errors = new[] { "Recurring payment not supported" } });
        }

        public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest)
        {
            return Task.FromResult(new RefundPaymentResult { Errors = new[] { "Refund method not supported" } });
        }

        public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
        {
            
            return Task.FromResult<IList<string>>(new List<string>());
        }

        public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest)
        {
            return Task.FromResult(new VoidPaymentResult { Errors = new[] { "Void method not supported" } });
        }

        public override string GetConfigurationPageUrl()
        {
            return $"{_webHelper.GetStoreLocation()}Admin/PaymentPayTabs/Configure";
        }

        public string PaymentMethodDescription => "Pay securely with your credit card through PayTabs";

        public Type GetPublicViewComponent()
        {
            return typeof(PaymentPayTabsViewComponent);
        }

        public override async Task InstallAsync()
        {
            var settings = new PayTabsPaymentSettings
            {
                UseSandbox = true,
                RegionId = 1 // Default to KSA
            };

            await _settingService.SaveSettingAsync(settings);

            // Install locales
            await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
            {
                ["Plugins.Payments.PayTabs.Fields.ServerKey"] = "Server Key",
                ["Plugins.Payments.PayTabs.Fields.ClientKey"] = "Client Key",
                ["Plugins.Payments.PayTabs.Fields.ProfileId"] = "Profile ID",
                ["Plugins.Payments.PayTabs.Fields.Region"] = "Region",
                ["Plugins.Payments.PayTabs.Fields.UseSandbox"] = "Use Sandbox",
                ["Plugins.Payments.PayTabs.Fields.AdditionalFee"] = "Additional Fee",
                ["Plugins.Payments.PayTabs.Fields.AdditionalFeePercentage"] = "Additional Fee Percentage",
                ["Plugins.Payments.PayTabs.PaymentMethodDescription"] = "Pay securely with credit card"
            });

            await base.InstallAsync();
        }

        public override async Task UninstallAsync()
        {
            await _settingService.DeleteSettingAsync<PayTabsPaymentSettings>();
            await _localizationService.DeleteLocaleResourcesAsync("Plugins.Payments.PayTabs");
            await base.UninstallAsync();
        }

        public Dictionary<string, object> DeserializeCustomValues(string customValuesXml)
        {
            if (string.IsNullOrWhiteSpace(customValuesXml))
            {
                return new Dictionary<string, object>();
            }

            var serializer = new XmlSerializer(typeof(DictionarySerializer));

            using (var textReader = new StringReader(customValuesXml))
            {
                using (var xmlReader = XmlReader.Create(textReader))
                {
                    var ds = serializer.Deserialize(xmlReader) as DictionarySerializer;
                    if (ds != null)
                        return ds.Dictionary;
                    return new Dictionary<string, object>();
                }
            }
        }

        
    }
}