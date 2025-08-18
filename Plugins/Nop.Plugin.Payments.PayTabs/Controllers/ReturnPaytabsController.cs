using System;
using System.Linq;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.Presentation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Http.Extensions;
using Nop.Plugin.Payments.PayTabs.Services;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Web.Framework.Controllers;
using Nop.Web.Models.Checkout;





namespace Nop.Plugin.Payments.PayTabs.Controllers
{
    
    public class ReturnPaytabsController : BaseController
    {
        private readonly IWorkContext _workContext;
        private readonly INotificationService _notificationService;
        private readonly IOrderService _orderService;
        private readonly ILogger _logger;
        private readonly IWorkflowMessageService _messageService;
        private readonly PayTabsPaymentService _payTabsPaymentService;

        public ReturnPaytabsController(
            IWorkContext workContext,
            INotificationService notificationService,
            IOrderService orderService,
            ILogger logger,
            IWorkflowMessageService messageService,
            PayTabsPaymentService payTabsPaymentService)
        {
            _workContext = workContext;
            _notificationService = notificationService;
            _orderService = orderService;
            _logger = logger;
            _messageService = messageService;
            _payTabsPaymentService = payTabsPaymentService;
        }

        [HttpPost("PaymentCallback")]
        [IgnoreAntiforgeryToken]

        public async Task<IActionResult> PaymentCallback()
        {
            var baseUri = $"{Request.Scheme}://{Request.Host}";
            try
            {
                //Extract PayTabs response data
                var tranRef = Request.Form["tran_ref"].FirstOrDefault();
                var cartId = Request.Form["cart_id"].FirstOrDefault();
                var respStatus = Request.Form["resp_status"].FirstOrDefault();
                var respCode = Request.Form["resp_code"].FirstOrDefault();
                var respMessage = Request.Form["resp_message"].FirstOrDefault();
                var amount = Request.Form["cart_amount"].FirstOrDefault();
                var currency = Request.Form["cart_currency"].FirstOrDefault();

                if (string.IsNullOrEmpty(tranRef) || string.IsNullOrEmpty(cartId))
                {
                    return BadRequest("Invalid callback data");
                }

               // Find the order by GUID
                if (Guid.TryParse(cartId, out var orderGuid))
                {

                    
                    var order = await _payTabsPaymentService.HandleWebhookAsync(orderGuid.ToString("N"));
                    if (order != null)
                    {
                        var orderNote = $"PayTabs Callback - Transaction Ref: {tranRef}, Status: {respStatus}, Code: {respCode}, Message: {respMessage}";

                        if (respStatus == "A") // Authorized/Approved
                        {
                            if (order.PaymentStatus == PaymentStatus.Pending)
                            {
                                order.PaymentStatus = PaymentStatus.Paid;
                                order.AuthorizationTransactionId = tranRef;
                                order.AuthorizationTransactionCode = respCode;
                                order.AuthorizationTransactionResult = respMessage;

                                await _orderService.UpdateOrderAsync(order);

                                // Add order note
                                await _orderService.InsertOrderNoteAsync(new OrderNote
                                {
                                    OrderId = order.Id,
                                    Note = $"Payment completed successfully. {orderNote}",
                                    DisplayToCustomer = false,
                                    CreatedOnUtc = DateTime.UtcNow
                                });

                                // Send order paid notification
                                var language = await _workContext.GetWorkingLanguageAsync();
                                await _messageService.SendOrderPaidCustomerNotificationAsync(order, language.Id);
                                await _messageService.SendOrderPaidStoreOwnerNotificationAsync(order, language.Id);
                            }
                        }
                        else
                        {
                            // Add order note
                            await _orderService.InsertOrderNoteAsync(new OrderNote
                            {
                                OrderId = order.Id,
                                Note = $"Payment failed. {orderNote}",
                                DisplayToCustomer = false,
                                CreatedOnUtc = DateTime.UtcNow
                            });
                        }
                    }
                }

                return Ok();
            }
            catch (Exception ex)
            {
                // Log the error but still return OK to PayTabs
                _logger.Error("Error processing PayTabs callback", ex);
                return Ok();
            }
        }
        [HttpGet]
        [HttpPost]
        [Route("PaymentReturn")]
        public async Task<IActionResult> PaymentReturn()
        {
            var baseUri = $"{Request.Scheme}://{Request.Host}";

            try
            {
                var tranRef = Request.Form["tran_ref"].FirstOrDefault();
                var respStatus = Request.Form["resp_status"].FirstOrDefault();
                var respCode = Request.Form["resp_code"].FirstOrDefault();
                var respMessage = Request.Form["resp_message"].FirstOrDefault();
                var cartId = Request.Form["cart_id"].FirstOrDefault();

                if (string.IsNullOrEmpty(cartId))
                {
                    return RedirectToRoute("Homepage");
                }

                var paymentRequest = HttpContext.Session
            .Get<ProcessPaymentRequest>(PayTabsDefault.PaymentRequestSessionKey);

                if (respStatus == "A")
                {
                    if (Guid.TryParse(cartId, out var orderGuid))
                    {
                        var order = await _payTabsPaymentService.HandleWebhookAsync(tranRef);
                        if (order != null)
                        {
                            var orderNote = $"PayTabs Callback - Transaction Ref: {tranRef}, Status: {respStatus}, Code: {respCode}, Message: {respMessage}";

                            if (order.PaymentStatus == PaymentStatus.Pending)
                            {
                                order.PaymentStatus = PaymentStatus.Paid;
                                order.OrderStatus = OrderStatus.Processing;
                                order.AuthorizationTransactionId = tranRef;
                                order.AuthorizationTransactionCode = respCode;
                                order.AuthorizationTransactionResult = respMessage;

                                await _orderService.UpdateOrderAsync(order);

                                // Add order note
                                await _orderService.InsertOrderNoteAsync(new OrderNote
                                {
                                    OrderId = order.Id,
                                    Note = $"Payment completed successfully. {orderNote}",
                                    DisplayToCustomer = false,
                                    CreatedOnUtc = DateTime.UtcNow
                                });

                                // Send order paid notification
                                var language = await _workContext.GetWorkingLanguageAsync();
                                await _messageService.SendOrderPaidCustomerNotificationAsync(order, language.Id);
                                await _messageService.SendOrderPaidStoreOwnerNotificationAsync(order, language.Id);
                            }
                            return Redirect($"{baseUri}/checkout/completed");
                        }
                    }
                        
                }
                return Redirect($"{baseUri}/cart");
            }
            catch (Exception ex)
            {
                _logger.Error("Error processing PayTabs return", ex);
                return RedirectToRoute("Homepage");
            }
        }

        [HttpPost]
        public async Task<IActionResult> PayNow(IFormCollection form)
        {
            return Json(new
            {
                update_section = new UpdateSectionJsonModel
                {
                    name = "payment-info",
                    html = await RenderPartialViewToStringAsync("OpcPaymentInfo", form)
                }
            });
        }
    }
}
