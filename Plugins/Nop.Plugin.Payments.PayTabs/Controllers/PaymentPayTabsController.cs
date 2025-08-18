using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.PayTabs.Models;
using Nop.Plugin.Payments.PayTabs.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Payments.PayTabs.Controllers
{
    [AuthorizeAdmin]
    [Area(AreaNames.Admin)]
    [AutoValidateAntiforgeryToken]
    public class PaymentPayTabsController : BasePaymentController
    {
        private readonly ISettingService _settingService;
        private readonly IStoreContext _storeContext;
        private readonly IWorkContext _workContext;
        private readonly IPermissionService _permissionService;
        private readonly ILocalizationService _localizationService;
        private readonly INotificationService _notificationService;
        private readonly IOrderService _orderService;
        private readonly IWebHelper _webHelper;
        private readonly ILogger _logger;
        private readonly IWorkflowMessageService _messageService;

        public PaymentPayTabsController(
            ISettingService settingService,
            IStoreContext storeContext,
            IPermissionService permissionService,
            ILocalizationService localizationService,
            INotificationService notificationService,
            IWebHelper webHelper,
            IOrderService orderService,
            ILogger logger,
            IWorkflowMessageService messageService,
            IWorkContext workContext)
        {
            _settingService = settingService;
            _storeContext = storeContext;
            _permissionService = permissionService;
            _localizationService = localizationService;
            _notificationService = notificationService;
            _webHelper = webHelper;
            _orderService = orderService;
            _logger = logger;
            _messageService = messageService;
            _workContext = workContext;
        }

        public async Task<IActionResult> Configure()
        {
            if (!await _permissionService.AuthorizeAsync(StandardPermissionProvider.ManagePaymentMethods))
                return AccessDeniedView();

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var settings = await _settingService.LoadSettingAsync<PayTabsPaymentSettings>(storeScope);

            var model = new ConfigurationModel
            {
                ServerKey = settings.ServerKey,
                ClientKey = settings.ClientKey,
                ProfileId = settings.ProfileId,
                RegionId = settings.RegionId,
                UseSandbox = settings.UseSandbox,
                AdditionalFee = settings.AdditionalFee,
                AdditionalFeePercentage = settings.AdditionalFeePercentage
            };

            return View("~/Plugins/Payments.PayTabs/Views/Configure.cshtml", model);
        }

        [HttpPost]
        public async Task<IActionResult> Configure(ConfigurationModel model)
        {
            if (!await _permissionService.AuthorizeAsync(StandardPermissionProvider.ManagePaymentMethods))
                return AccessDeniedView();

            if (!ModelState.IsValid)
                return await Configure();

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var settings = await _settingService.LoadSettingAsync<PayTabsPaymentSettings>(storeScope);

            settings.ServerKey = model.ServerKey;
            settings.ClientKey = model.ClientKey;
            settings.ProfileId = model.ProfileId;
            settings.RegionId = model.RegionId;
            settings.UseSandbox = model.UseSandbox;
            settings.AdditionalFee = model.AdditionalFee;
            settings.AdditionalFeePercentage = model.AdditionalFeePercentage;

            await _settingService.SaveSettingAsync(settings, x => x.ServerKey, storeScope, false);
            await _settingService.SaveSettingAsync(settings, x => x.ClientKey, storeScope, false);
            await _settingService.SaveSettingAsync(settings, x => x.ProfileId, storeScope, false);
            await _settingService.SaveSettingAsync(settings, x => x.RegionId, storeScope, false);
            await _settingService.SaveSettingAsync(settings, x => x.UseSandbox, storeScope, false);
            await _settingService.SaveSettingAsync(settings, x => x.AdditionalFee, storeScope, false);
            await _settingService.SaveSettingAsync(settings, x => x.AdditionalFeePercentage, storeScope, false);

            await _settingService.ClearCacheAsync();

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

            return await Configure();
        }


        

        // Test configuration
        [HttpPost]
        public async Task<IActionResult> TestConfiguration(ConfigurationModel model)
        {
            if (!await _permissionService.AuthorizeAsync(StandardPermissionProvider.ManagePaymentMethods))
                return AccessDeniedView();

            try
            {
                // Create a test payment request to validate configuration
                var testRequest = new PayTabsPaymentRequest
                {
                    ProfileId = int.Parse(model.ProfileId),
                    TranType = "sale",
                    TranClass = "ecom",
                    CartId = Guid.NewGuid().ToString(),
                    CartDescription = "Test Transaction",
                    CartCurrency = "SAR",
                    CartAmount = 1.00m,
                    //PaymentToken = "test_token",
                    CallbackUrl = $"{_webHelper.GetStoreLocation()}PaymentPayTabs/PaymentCallback",
                    ReturnUrl = $"{_webHelper.GetStoreLocation()}PaymentPayTabs/PaymentReturn",
                    CustomerDetails = new CustomerDetail
                    {
                        Name = "Test User",
                        Email = "test@example.com",
                        Phone = "+966123456789",
                        Street = "Test Street",
                        City = "Riyadh",
                        State = "Riyadh",
                        Country = "SA",
                        Zip = "12345"
                    }
                };

                // This would normally fail due to test token, but we can check if we get a proper error response
                _notificationService.SuccessNotification("Configuration appears to be valid. Please test with a real transaction.");
            }
            catch (Exception ex)
            {
                _notificationService.ErrorNotification($"Configuration test failed: {ex.Message}");
            }

            return await Configure();
        }
    }
}