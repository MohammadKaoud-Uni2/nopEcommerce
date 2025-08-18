using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Core.Http.Extensions;
using Nop.Plugin.Payments.PayTabs.Domain.Requests;
using Nop.Plugin.Payments.PayTabs.Domain.Responses;
using Nop.Plugin.Payments.PayTabs.Models;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Stores;
using Nop.Services.Tax;

namespace Nop.Plugin.Payments.PayTabs.Services
{
    public class PayTabsPaymentService
    {
        private readonly ISettingService _settingService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger _logger;
        private readonly IStoreContext _storeContext;
        private readonly IStoreService _storeService;
        private readonly ITaxService _taxService;
        private readonly IWorkContext _workContext;
        private readonly CurrencySettings _currencySettings;
        private readonly IAddressService _addresService;
        private readonly ICheckoutAttributeParser _checkoutAttributeParser;
        private readonly ICountryService _countryService;
        private readonly ICurrencyService _currencyService;
        private readonly IOrderTotalCalculationService _orderTotalCalculationService;
        private readonly IProductService _productService;
        private readonly IShoppingCartService _shoppingCartService;
        private readonly IStateProvinceService _stateProvinceService;
        private readonly IWebHelper _webHelper;
        private readonly IActionContextAccessor _actionContextAccessor;
        private readonly IOrderProcessingService _orderProcessingService;
        private readonly IOrderService _orderService;
        private readonly ICustomerService _customerService;
        

        public PayTabsPaymentService(
            ISettingService settingService,
            IHttpClientFactory httpClientFactory,
            ILogger logger, IStoreContext storeContext,
            IStoreService storeService,
            ITaxService taxService,
            IWorkContext workContext,
            CurrencySettings currencySettings, IActionContextAccessor actionContextAccessor, IAddressService addresService, ICheckoutAttributeParser checkoutAttributeParser, ICountryService countryService, ICurrencyService currencyService, IOrderTotalCalculationService orderTotalCalculationService, IProductService productService, IShoppingCartService shoppingCartService, IStateProvinceService stateProvinceService, IWebHelper webHelper, IOrderProcessingService orderProcessingService, IOrderService orderService, ICustomerService customerService)
        {
            _settingService = settingService;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _storeContext = storeContext;
            _storeService = storeService;
            _taxService = taxService;
            _workContext = workContext;
            _currencySettings = currencySettings;
            _addresService = addresService;
            _checkoutAttributeParser = checkoutAttributeParser;
            _countryService = countryService;
            _currencyService = currencyService;
            _orderTotalCalculationService = orderTotalCalculationService;
            _productService = productService;
            _shoppingCartService = shoppingCartService;
            _stateProvinceService = stateProvinceService;
            _webHelper = webHelper;
            _orderProcessingService = orderProcessingService;
            _orderService = orderService;
            _actionContextAccessor = actionContextAccessor;
            _customerService = customerService;
        }

        public async Task<(PaymentInfoModel Result, string Error)> CreateOrderAsync(PayTabsPaymentSettings settings,string orderGuid)
        {
            return await HandleFunctionAsync(async () =>
            {
                var customer = await _workContext.GetCurrentCustomerAsync();
                var store = await _storeContext.GetCurrentStoreAsync();

                var currency = (await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId));
                if (currency == null)
                    throw new NopException("Primary store currency not set");

                var shoppingCart = (await _shoppingCartService
                      .GetShoppingCartAsync(customer, Core.Domain.Orders.ShoppingCartType.ShoppingCart, store.Id))
                      .ToList();
                var shippingAddress = await _addresService.GetAddressByIdAsync(customer.ShippingAddressId ?? 0);
                var billingAddress = await _addresService.GetAddressByIdAsync(customer.BillingAddressId ?? 0);
                var province = await _stateProvinceService.GetStateProvinceByIdAsync(billingAddress.StateProvinceId ?? 0);
                var country = await _countryService.GetCountryByIdAsync(shippingAddress.CountryId ?? 0);


                //prepare purchase unit details
                var taxTotal = Math.Round((await _orderTotalCalculationService.GetTaxTotalAsync(shoppingCart, false)).taxTotal, 2);
                var (cartShippingTotal, _, _) = await _orderTotalCalculationService.GetShoppingCartShippingTotalAsync(shoppingCart, false);
                var shippingTotal = Math.Round(cartShippingTotal ?? decimal.Zero, 2);
                var (shoppingCartTotal, _, _, _, _, _) = await _orderTotalCalculationService
                    .GetShoppingCartTotalAsync(shoppingCart, usePaymentMethodAdditionalFee: false);
                var orderTotal = Math.Round((shoppingCartTotal * currency.Rate) ?? decimal.Zero, 2);

                var result = new PaymentInfoModel();
                result.StoreId = store.Id;
                result.CustomerId = customer.Id;
                result.OrderTotal = orderTotal;

                // Get customer information
                if (currency == null)
                    throw new NopException("Primary store currency not set");

                // Create payment request with order information
                var paymentRequest = new PayTabsPaymentRequest
                {
                    ProfileId = int.Parse(settings.ProfileId),
                    TranType = "sale",
                    TranClass = "ecom",
                    CartId = orderGuid.ToString(),
                    CartDescription = $"Order:{orderGuid}",
                    CartCurrency = "AED",
                    CartAmount = orderTotal,
                    //PaymentToken = token,
                    //CallbackUrl = $"https://ee510f7d8b4e.ngrok-free.app/ReturnPaytabs/PaymentCallback",
                    //ReturnUrl = $"https://ee510f7d8b4e.ngrok-free.app/ReturnPaytabs/PaymentReturn",
                    CallbackUrl = $"{_webHelper.GetStoreLocation()}ReturnPaytabs/PaymentCallback",
                    ReturnUrl = $"{_webHelper.GetStoreLocation()}ReturnPaytabs/PaymentReturn",
                    CustomerDetails = new CustomerDetail
                    {
                        Name = $"{billingAddress?.FirstName} {billingAddress?.LastName}".Trim(),
                        Email = customer?.Email ?? customer?.Username,
                        Phone = billingAddress?.PhoneNumber,
                        Street = billingAddress?.Address1,
                        City = billingAddress?.City,
                        State = province?.Name,
                        Country = country.TwoLetterIsoCode ?? "UAE",
                        Zip = billingAddress?.ZipPostalCode
                    },
                    ShippingDetails = new ShippingDetail
                    {
                        Name = $"{shippingAddress?.FirstName} {shippingAddress?.LastName}".Trim(),
                        Email = shippingAddress?.Email ?? customer.Email,
                        Phone = shippingAddress?.PhoneNumber,
                        Street = shippingAddress?.Address1,
                        City = shippingAddress?.City,
                        State = province?.Name,
                        Country = country.TwoLetterIsoCode ?? "UAE",
                        Zip = shippingAddress?.ZipPostalCode
                    },
                };
                
                var paymentResponse = await ProcessPaymentAsync(paymentRequest);


                if (paymentResponse.IsSuccess && !string.IsNullOrEmpty(paymentResponse.redirect_url))
                {
                    result.RedirectUrl = paymentResponse.redirect_url;

                    var paymentRequestDb = new ProcessPaymentRequest
                    {
                        StoreId = store.Id,
                        OrderGuid = Guid.Parse(orderGuid),
                        CustomerId = customer.Id,
                        OrderTotal = orderTotal,
                        PaymentMethodSystemName = PayTabsDefault.SystemName
                    };
                    var placeOrder = await _orderProcessingService.PlaceOrderAsync(paymentRequestDb);
                    var order = placeOrder.PlacedOrder;

                    if (order != null)
                    {
                         var t=order.Id;
                        _logger.Information($"Order {order.Id} placed immediately after payment processing.");
                    }
                }

                if (paymentResponse.IsSuccess && !string.IsNullOrEmpty(paymentResponse.redirect_url))
                {
                    result.RedirectUrl = paymentResponse.redirect_url;
                }
                
                return result;
            });
        }

        public async Task<Order> HandleWebhookAsync(string tranRef)
        {
            var settings = await _settingService.LoadSettingAsync<PayTabsPaymentSettings>();

            var store = await _storeContext.GetCurrentStoreAsync();
            OrderDetailResponse orderDetail = await GetOrderDetail(tranRef);

            var customer = await _customerService.GetCustomerByEmailAsync(orderDetail.CustomerDetail.Email);
            if(customer is null)
                customer = await _customerService.GetCustomerByUsernameAsync(orderDetail.CustomerDetail.Email);

            //create guest if not exists
            if (customer is null)
            {
                customer = await _customerService.InsertGuestCustomerAsync();
            }

            var paymentRequest = new ProcessPaymentRequest()
            {
                StoreId = store.Id,
                OrderGuid = Guid.Parse(orderDetail.CartId),
                CustomerId = customer != null ? customer.Id : 0,
                OrderTotal = orderDetail.CartAmount,
                PaymentMethodSystemName = PayTabsDefault.SystemName
            };
            var placeOrder = await _orderProcessingService.PlaceOrderAsync(paymentRequest);
            var order = placeOrder.PlacedOrder;

            if (order is null)
            {
                throw new NopException($"Could not find an order {orderDetail.CartId}");
            }

            return order;
        }

        private async Task<OrderDetailResponse> GetOrderDetail(string tranRef)
        {
            try
            {
                var settings = await _settingService.LoadSettingAsync<PayTabsPaymentSettings>();

                var request = new OrderDetailRequest()
                {
                    ProfileId = settings.ProfileId,
                    TranRef = tranRef
                };
                
                string url = GetTranRefUrl(settings.RegionId, settings.UseSandbox);
                var requestJSON = JsonConvert.SerializeObject(request);
                var httpContent = new StringContent(requestJSON, System.Text.Encoding.UTF8, "application/json");
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Add("Authorization", settings.ServerKey);
                var responseMessage = await client.PostAsync(url, httpContent).ConfigureAwait(false);

                var responseContent = await responseMessage.Content.ReadAsStringAsync();

                if (responseMessage.IsSuccessStatusCode)
                {
                    var paymentResponse = JsonConvert.DeserializeObject<OrderDetailResponse>(responseContent);
                    return paymentResponse;
                }
                else
                {
                    await _logger.ErrorAsync($"PayTabs API Error: {responseMessage.StatusCode} - {responseContent}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync("Error processing PayTabs payment", ex);
                return null;
            }
        }

        public async Task<PayTabsPaymentResponse> ProcessPaymentAsync(PayTabsPaymentRequest request)
        {
            try
            {
                var settings = await _settingService.LoadSettingAsync<PayTabsPaymentSettings>();
                string url = GetApiUrl(settings.RegionId, settings.UseSandbox);
                var requestJSON = JsonConvert.SerializeObject(request);
                var httpContent = new StringContent(requestJSON, System.Text.Encoding.UTF8, "application/json");
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Clear();


                client.DefaultRequestHeaders.Add("Authorization", settings.ServerKey.Trim());

                var responseMessage = await client.PostAsync(url, httpContent).ConfigureAwait(false);


                var responseContent = await responseMessage.Content.ReadAsStringAsync();

                if (responseMessage.IsSuccessStatusCode)
                {
                    var paymentResponse = JsonConvert.DeserializeObject<PayTabsPaymentResponse>(responseContent);
                    paymentResponse.IsSuccess = true;
                  //  _orderService.InsertOrderAsync()
                    return paymentResponse;
                    
                }
                else
                {
                    var x=responseContent.ToString();

                    
                    await _logger.ErrorAsync($"PayTabs API Error: {responseMessage.StatusCode} - {responseContent}");
                    return new PayTabsPaymentResponse { IsSuccess = false, Message = "Payment processing failed" };
                }
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync("Error processing PayTabs payment", ex);
                return new PayTabsPaymentResponse { IsSuccess = false, Message = ex.Message };
            }
        }

        
        #region Utilities
        /// <summary>
        /// Handle function and get result
        /// </summary>
        /// <typeparam name="TResult">Result type</typeparam>
        /// <param name="function">Function</param>
        /// <returns>
        /// A task that represents the asynchronous operation
        /// The task result contains the result; error message if exists
        /// </returns>
        private async Task<(TResult Result, string Error)> HandleFunctionAsync<TResult>(Func<Task<TResult>> function)
        {
            try
            {
                //invoke function
                return (await function(), default);
            }
            catch (Exception exception)
            {
                //get a short error message
                var message = exception.Message;
                //log errors
                var logMessage = $"{PayTabsDefault.SystemName} error: {System.Environment.NewLine}{message}";
                await _logger.ErrorAsync(logMessage, exception);

                return (default, message);
            }
        }
        #endregion

        private string GetApiUrl(int regionId, bool useSandbox)
        {
            var domains = new Dictionary<int, string>
            {
                { 1, "https://secure.paytabs.sa" }, // KSA
                { 2, "https://secure.paytabs.com" }, // UAE
                { 3, "https://secure.paytabs.eg" }, // Egypt
                { 4, "https://secure.paytabs.om" }, // Oman
                { 5, "https://secure.paytabs.jo" }, // Jordan
                { 6, "https://secure.paytabs.kw" }, // Kuwait
                { 7, "https://secure.paytabs.com" } // Global
            };

            var domain = domains.GetValueOrDefault(regionId, domains[7]);
            return $"{domain}/payment/request";
        }

        private string GetTranRefUrl(int regionId, bool useSandbox)
        {
            var domains = new Dictionary<int, string>
            {
                { 1, "https://secure.paytabs.sa" }, // KSA
                { 2, "https://secure.paytabs.com" }, // UAE
                { 3, "https://secure.paytabs.eg" }, // Egypt
                { 4, "https://secure.paytabs.om" }, // Oman
                { 5, "https://secure.paytabs.jo" }, // Jordan
                { 6, "https://secure.paytabs.kw" }, // Kuwait
                { 7, "https://secure.paytabs.com" } // Global
            };

            var domain = domains.GetValueOrDefault(regionId, domains[7]);
            return $"{domain}/payment/query";
        }

        public string GetPayLibJsUrl(int regionId)
        {
            var domains = new Dictionary<int, string>
            {
                { 1, "https://secure.paytabs.sa" }, // KSA
                { 2, "https://secure.paytabs.com" }, // UAE
                { 3, "https://secure.paytabs.eg" }, // Egypt
                { 4, "https://secure.paytabs.om" }, // Oman
                { 5, "https://secure.paytabs.jo" }, // Jordan
                { 6, "https://secure.paytabs.kw" }, // Kuwait
                { 7, "https://secure.paytabs.com" } // Global
            };

            var domain = domains.GetValueOrDefault(regionId, domains[7]);
            return $"{domain}/payment/js/paylib.js";
        }
    }

    public class PayTabsPaymentRequest
    {
        [JsonProperty(PropertyName = "profile_id")]
        public int ProfileId { get; set; }

        [JsonProperty(PropertyName = "tran_type")]
        public string TranType { get; set; } = "sale";

        [JsonProperty(PropertyName = "tran_class")]
        public string TranClass { get; set; } = "ecom";

        [JsonProperty(PropertyName = "cart_id")]
        public string CartId { get; set; }

        [JsonProperty(PropertyName = "cart_description")]
        public string CartDescription { get; set; }

        [JsonProperty(PropertyName = "cart_amount")]
        public decimal CartAmount { get; set; }

        [JsonProperty(PropertyName = "cart_currency")]
        public string CartCurrency { get; set; }

        [JsonProperty(PropertyName = "customer_details", NullValueHandling = NullValueHandling.Ignore)]
        public CustomerDetail CustomerDetails { get; set; }

        [JsonProperty(PropertyName = "shipping_details", NullValueHandling = NullValueHandling.Ignore)]
        public ShippingDetail ShippingDetails { get; set; }

        [JsonProperty(PropertyName = "card_details", NullValueHandling = NullValueHandling.Ignore)]
        public CardDetail CardDetails { get; set; }

        [JsonProperty(PropertyName = "return", NullValueHandling = NullValueHandling.Ignore)]
        public string ReturnUrl { get; set; }

        [JsonProperty(PropertyName = "callback", NullValueHandling = NullValueHandling.Ignore)]
        public string CallbackUrl { get; set; }

        [JsonProperty(PropertyName = "payment_token", NullValueHandling = NullValueHandling.Ignore)]
        public string PaymentToken { get; set; }
    }

    public class CustomerDetail
    {
        [JsonProperty(PropertyName = "name")]
        public string Name { get; set; }

        [JsonProperty(PropertyName = "email")]
        public string Email { get; set; }

        [JsonProperty(PropertyName = "phone")]
        public string Phone { get; set; }

        [JsonProperty(PropertyName = "street1")]
        public string Street { get; set; }

        [JsonProperty(PropertyName = "city")]
        public string City { get; set; }

        [JsonProperty(PropertyName = "state")]
        public string State { get; set; }

        [JsonProperty(PropertyName = "country")]
        public string Country { get; set; }

        [JsonProperty(PropertyName = "zip")]
        public string Zip { get; set; }
    }

    public class CardDetail
    {
        [JsonProperty(PropertyName = "pan")]
        public string Pan { get; set; }

        [JsonProperty(PropertyName = "cvv")]
        public string Cvv { get; set; }

        [JsonProperty(PropertyName = "expiry_month")]
        public int ExpiryMonth { get; set; }

        [JsonProperty(PropertyName = "expiry_year")]
        public int ExpiryYear { get; set; }
    }

    public class ShippingDetail
    {
        [JsonProperty(PropertyName = "name")]
        public string Name { get; set; }

        [JsonProperty(PropertyName = "email")]
        public string Email { get; set; }

        [JsonProperty(PropertyName = "phone")]
        public string Phone { get; set; }

        [JsonProperty(PropertyName = "street1")]
        public string Street { get; set; }

        [JsonProperty(PropertyName = "city")]
        public string City { get; set; }

        [JsonProperty(PropertyName = "state")]
        public string State { get; set; }

        [JsonProperty(PropertyName = "country")]
        public string Country { get; set; }

        [JsonProperty(PropertyName = "zip")]
        public string Zip { get; set; }
    }

    public class CreditCardInfo
    {
        [JsonProperty(PropertyName = "")]
        [Display(Name = "Card Number")]
        public string CardNumber { get; set; }

        [JsonProperty(PropertyName = "")]
        [Display(Name = "Expiry Month")]
        public string ExpiryMonth { get; set; }

        [JsonProperty(PropertyName = "")]
        [Display(Name = "Expiry Year")]
        public string ExpiryYear { get; set; }

        [JsonProperty(PropertyName = "")]
        [Display(Name = "CVV")]
        public string CVV { get; set; }

        [JsonProperty(PropertyName = "")]
        [Display(Name = "Cardholder Name")]
        public string CardholderName { get; set; }
    }

    public class PayTabsPaymentResponse
    {
        public string tran_ref { get; set; }
        public string redirect_url { get; set; }
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
    }
}