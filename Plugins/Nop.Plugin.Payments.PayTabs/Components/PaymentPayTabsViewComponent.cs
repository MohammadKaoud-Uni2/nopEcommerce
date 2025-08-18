using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Nop.Core.Http.Extensions;
using Nop.Plugin.Payments.PayTabs.Services;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.PayTabs.Components
{
    public class PaymentPayTabsViewComponent : NopViewComponent
    {
        private readonly PayTabsPaymentSettings _settings;
        private readonly PayTabsPaymentService _payTabsPaymentService;
        private readonly IPaymentService _paymentService;
        private readonly ILocalizationService _localizationService;
        private readonly INotificationService _notificationService;
        private readonly IActionContextAccessor _actionContextAccessor;

        public PaymentPayTabsViewComponent(
            PayTabsPaymentSettings settings,
            PayTabsPaymentService payTabsPaymentService,
            IPaymentService paymentService,
            ILocalizationService localizationService,
            INotificationService notificationService,
            IActionContextAccessor actionContextAccessor)
        {
            _settings = settings;
            _payTabsPaymentService = payTabsPaymentService;
            _paymentService = paymentService;
            _localizationService = localizationService;
            _notificationService = notificationService;
            _actionContextAccessor = actionContextAccessor;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var paymentRequest = new ProcessPaymentRequest();
            _paymentService.GenerateOrderGuid(paymentRequest);

            //try to create an order
            var (model, error) = await _payTabsPaymentService.CreateOrderAsync(_settings, paymentRequest.OrderGuid.ToString());

            if (model != null)
            {
                //prepare payment request GUID
                paymentRequest.CustomerId = model.CustomerId;
                paymentRequest.OrderTotal = model.OrderTotal;
                paymentRequest.StoreId = model.StoreId;
                paymentRequest.OrderGuidGeneratedOnUtc = DateTime.Now.ToUniversalTime();
                paymentRequest.PaymentMethodSystemName = PayTabsDefault.SystemName;

                model.OrderGuid = paymentRequest.OrderGuid.ToString();

                //save order details for future using
                var orderGuidKey = await _localizationService.GetResourceAsync("Plugins.Payments.PayTabs.PayTabsOrderId");
            }
            else if (!string.IsNullOrEmpty(error))
            {
                _notificationService.ErrorNotification(error);
            }


            _actionContextAccessor.ActionContext.HttpContext.Session
                .Set<ProcessPaymentRequest>(PayTabsDefault.PaymentRequestSessionKey, paymentRequest);

            return View("~/Plugins/Payments.PayTabs/Views/PaymentInfo.cshtml", model);
        }
    }
}