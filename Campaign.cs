namespace Walter;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<DiscountKind>))]
public enum DiscountKind { Amount, Percent, Price }

public sealed record Campaign
{
    public DiscountKind Kind {get;set;}
    public decimal Value {get;set;}=10;
    public int Days {get;set;}=7;
    public DateTime? StartUtc {get;set;}
    public decimal? PreviousLow {get;set;}

    public DateTime? EndUtc()=>Days is >=1 and <=3650 && StartUtc is DateTime start && start.Year<9990
        ? start.AddDays(Days) : null;

    public decimal Discounted(decimal price){
        if(Value is <=0 or >999999.99m || decimal.Round(Value,2)!=Value)return 0;
        return Kind switch {
            DiscountKind.Amount=>price-Value,
            DiscountKind.Percent=>decimal.Round(price*(100-Value)/100,2,MidpointRounding.AwayFromZero),
            DiscountKind.Price=>Value,
            _=>0
        };
    }

    public string Label(string currency)=>Kind switch {
        DiscountKind.Amount=>$"{Value:0.##} {currency} off",
        DiscountKind.Percent=>$"{Value:0.##}% off",
        _=>"Special price"
    };
}
