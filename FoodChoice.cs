namespace Walter;

public record IngredientPrice(string Name,decimal Add,decimal Remove);

public sealed class FoodChoice
{
    public List<string> Added {get;set;}=[];
    public List<string> Removed {get;set;}=[];
    public string Note {get;set;}="";
    public static string[] Names(string text)=>text.Split([',',';','\r','\n'],StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public bool Valid(Product product,Catalog catalog){
        if(Note==null || Note.Length>500 || Added==null || Removed==null || Added.Count>50)return false;
        var included=Names(product.Ingredients);
        return Removed.All(included.Contains) && Added.All(a=>catalog.IngredientPrices.Any(p=>p.Name==a))
            && Added.Concat(Removed).Distinct(StringComparer.OrdinalIgnoreCase).Count()==Added.Count+Removed.Count;
    }

    public OrderLine Customize(OrderLine line,Catalog catalog){
        decimal adjustment=0;
        var changes=new List<string>();
        foreach(var name in Removed){
            var credit=catalog.IngredientPrices.Find(p=>p.Name.Equals(name,StringComparison.OrdinalIgnoreCase))?.Remove??0;
            adjustment-=credit;
            changes.Add($"No {name} (−{credit:0.00} {catalog.Currency})");
        }
        foreach(var name in Added){
            var cost=catalog.IngredientPrices.Single(p=>p.Name==name).Add;
            adjustment+=cost;
            changes.Add($"Extra {name} (+{cost:0.00} {catalog.Currency})");
        }
        return line with {
            Price=line.Price+adjustment, RegularPrice=line.RegularPrice+adjustment,
            Ingredients=string.Join(", ",Names(line.Ingredients??"").Where(n=>!Removed.Contains(n)).Concat(Added)),
            Changes=changes.Count==0?null:string.Join(" · ",changes),
            Note=string.IsNullOrWhiteSpace(Note)?null:Note.Trim()
        };
    }
}
