using Nop.Core.Configuration;

public class PayTabsPaymentSettings : ISettings
{
    public string ServerKey { get; set; }
    public string ClientKey { get; set; }
    public string ProfileId { get; set; }
    public int RegionId { get; set; }
    public bool UseSandbox { get; set; }
    public decimal AdditionalFee { get; set; }
    public bool AdditionalFeePercentage { get; set; }
}