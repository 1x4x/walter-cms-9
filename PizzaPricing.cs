namespace Walter;

public enum PizzaSize { Standard, Family, Children }

public sealed record PizzaPricing(decimal? BasePrice=null,decimal? FamilyExtra=null,decimal? ChildrenDiscount=null)
{
    public const string Part="Compose Pizza";
    public static readonly Guid CustomId=new("cb2e43ee-8937-49a6-915a-20aec3feeb13");
    public Product? BaseProduct()=>BasePrice is >0 ? new Product {
        Id=CustomId, Name="Custom pizza", Price=BasePrice.Value, PizzaSizes=true
    } : null;
    public static string Label(PizzaSize size)=>size switch{
        PizzaSize.Family=>"Family pizza", PizzaSize.Children=>"Children’s pizza", _=>"Standard"
    };
    public bool Available(Product item,PizzaSize size)=>size==PizzaSize.Standard ||
        (item.OffersSizes() && (size switch{
            PizzaSize.Family=>FamilyExtra is >=0,
            PizzaSize.Children=>ChildrenDiscount is >=0,
            _=>false
        }));
    public decimal Adjustment(PizzaSize size)=>size switch{
        PizzaSize.Family=>FamilyExtra!.Value, PizzaSize.Children=>-ChildrenDiscount!.Value, _=>0
    };
}

public static class PizzaMenu
{
    public static bool OffersSizes(this Product item)=>item.PizzaSizes??
        item.Category.Contains("pizz",StringComparison.OrdinalIgnoreCase);
    public static bool HasComposer(this Site site)=>site.Pages.Any(page=>
        page.Rows.Any(row=>row.Any(b=>b.Kind==PizzaPricing.Part)));
    public static IEnumerable<Product> BasketProducts(this Site site,Shop shop){
        var catalog=site.For(shop);
        foreach(var product in catalog.Products)yield return product;
        if(shop==Shop.Food && site.HasComposer() && catalog.Pizza.BaseProduct() is {} pizza)yield return pizza;
    }
}
