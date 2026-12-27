namespace Walter;

public sealed record ItemSales(Guid Id,string Name,int Units,int Previous,decimal Gross,int CampaignUnits);

public sealed record SalesReport(int PaidOrders,int UnpaidOrders,List<ItemSales> Rows)
{
    public static SalesReport Build(IEnumerable<Purchase> orders,Catalog catalog,int days,DateTimeOffset now){
        var start=now.AddDays(-days);
        var comparison=start.AddDays(-days);
        var eligible=orders.Where(o=>o.Currency==catalog.Currency && !o.TestPayment &&
            o.Shipping!="Cancelled" && o.Created>=comparison && o.Created<=now).ToList();
        var paid=eligible.Where(o=>o.Payment=="Paid").ToList();
        var products=catalog.Products.ToDictionary(p=>p.Id);
        var rows=paid.SelectMany(o=>o.Lines.Select(line=>(line,current:o.Created>=start)))
            .GroupBy(x=>x.line.Id).Select(group=>{
                var current=group.Where(x=>x.current).Select(x=>x.line).ToList();
                return new ItemSales(group.Key,products.GetValueOrDefault(group.Key)?.Name??group.First().line.Name,
                    current.Sum(l=>l.Quantity),group.Where(x=>!x.current).Sum(x=>x.line.Quantity),
                    current.Sum(l=>l.Quantity*l.Price),current.Where(l=>l.RegularPrice>l.Price).Sum(l=>l.Quantity));
            }).ToList();
        var seen=rows.Select(r=>r.Id).ToHashSet();
        rows.AddRange(catalog.Products.Where(p=>!seen.Contains(p.Id)).Select(p=>new ItemSales(p.Id,p.Name,0,0,0,0)));
        return new(paid.Count(o=>o.Created>=start),
            eligible.Count(o=>o.Created>=start && o.Payment=="Manual"),rows);
    }
}
