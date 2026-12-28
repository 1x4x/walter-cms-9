namespace Walter;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<Shop>))]
public enum Shop { Products, Catering, Food }
public static class Shops
{
    public static readonly Shop[] All=Enum.GetValues<Shop>();
    public static string Label(this Shop shop)=>shop==Shop.Products?"Product":shop.ToString();
    public static string CatalogTitle(this Shop shop)=>shop==Shop.Products?"Products":shop+" Products";
    public static string BasketKey(this Shop shop)=>shop==Shop.Products?"walter-cart":"walter-cart-"+shop;
    public static string OrdersPath(this Shop shop)=>shop==Shop.Products?"/admin/orders":"/admin/orders/"+shop.ToString().ToLowerInvariant();
    public static string Icon(this Shop shop)=>shop switch{Shop.Catering=>"utensils",Shop.Food=>"pizza",_=>"shopping-bag"};
}
public class Catalog
{
    public PizzaPricing Pizza {get;set;}=new();
    public List<IngredientPrice> IngredientPrices {get;set;}=[];
    public Dictionary<string,string> CategoryNotes {get;set;}=[];
    public List<Product> Products {get;set;}=[];
    public decimal? VatRate {get;set;}
    public decimal EffectiveVat(Shop shop)=>VatRate ?? (shop switch{Shop.Food=>6m,Shop.Catering=>12m,_=>25m});
    public bool DiscordOrdersEnabled {get;set;}
    public bool StripeEnabled {get;set;}
    public string Currency {get;set;}="SEK";
}
