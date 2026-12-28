using Stripe.Checkout;
using System.Text.Json;

namespace Walter;

public sealed record Product : System.Text.Json.Serialization.IJsonOnDeserialized
{
    public Guid Id {get;init;}=Guid.NewGuid();
    public string Name {get;set;}="";
    public string Description {get;set;}="";
    public bool? PizzaSizes {get;set;}
    public string Ingredients {get;set;}="";
    public string Category {get;set;}="";
    public string Cover {get;set;}="";
    public decimal? VatRate {get;set;}
    public decimal Price {get;set;}
    public decimal? SalePrice {get;set;}
    public decimal? PreviousLow {get;set;}
    public int SaleDays {get;set;}=14;
    public DateTimeOffset? SaleEndsUtc {get;set;}
    public List<Campaign> Campaigns {get;set;}=[];

    void System.Text.Json.Serialization.IJsonOnDeserialized.OnDeserialized(){
        // Preserve the original deadline of single-price sales from older sites.
        if(SaleEndsUtc is {} end && SalePrice is decimal sale && SaleDays is >=1 and <=3650){
            Campaigns.Add(new Campaign {Kind=DiscountKind.Price,Value=sale,Days=SaleDays,
                StartUtc=end.UtcDateTime.AddDays(-SaleDays),PreviousLow=PreviousLow});
            SalePrice=PreviousLow=null;
            SaleEndsUtc=null;
        }
    }

    public Campaign? ActiveAt(DateTimeOffset now){
        Campaign? best=null;
        var lowest=Price;
        foreach(var offer in Campaigns){
            if(!(offer.StartUtc<=now.UtcDateTime && now.UtcDateTime<offer.EndUtc()))continue;
            var price=offer.Discounted(Price);
            if(price>0 && price<lowest){best=offer;lowest=price;}
        }
        return best;
    }
    public decimal PriceAt(DateTimeOffset now)=>ActiveAt(now)?.Discounted(Price)??Price;
    public bool Matches(Product? other)=>other!=null && Campaigns.SequenceEqual(other.Campaigns)
        && (this with {Campaigns=other.Campaigns})==other;
}
public sealed record DeliveryAddress
{
    public string Name {get;set;}="";
    public string Email {get;set;}="";
    public string Street {get;set;}="";
    public string City {get;set;}="";
    public string PostalCode {get;set;}="";
    public string Country {get;set;}="";
    internal bool Valid => new[]{Name,Email,Street,City,PostalCode,Country}.All(s=>!string.IsNullOrWhiteSpace(s)&&s.Length<=200)
        && System.Net.Mail.MailAddress.TryCreate(Email,out var m) && m.Address==Email;
}
public record OrderLine(Guid Id,string Name,decimal Price,int Quantity,string? Ingredients=null,decimal? VatRate=null)
{
    public string? Note {get;init;}
    public string? Changes {get;init;}
    public static List<OrderLine> Build(Product product,int qty,Catalog catalog,Shop shop,DateTimeOffset now,List<FoodChoice>? choices){
        var line=From(product,qty,catalog,shop,now);
        if(shop!=Shop.Food || choices==null)return [line];
        if(choices.Count!=qty || choices.Any(c=>c==null || !c.Valid(product,catalog)))
            throw new InvalidOperationException("Ingredient options changed. Reload and review your food basket.");
        return choices.Select(c=>c.Customize(line,catalog)).GroupBy(l=>l)
            .Select(g=>g.Key with {Quantity=g.Count()}).ToList();
    }
    public decimal? RegularPrice {get;init;}
    public static OrderLine From(Product p,int qty,Catalog catalog,Shop shop,DateTimeOffset now)=>
        new(p.Id,p.Name,p.PriceAt(now),qty,shop==Shop.Products?null:p.Ingredients,p.VatRate??catalog.EffectiveVat(shop)){RegularPrice=p.Price};
}
public record Purchase(Guid Id,DateTimeOffset Created,DeliveryAddress Address,List<OrderLine> Lines,string Currency,string Payment)
{
    public Shop Shop {get;init;}
    public decimal Total=>Lines.Sum(l=>l.Price*l.Quantity);
    public string Number=>Id.ToString("N")[..10].ToUpperInvariant();
    public bool TestPayment {get;init;}
    public string Shipping {get;init;}="New";
    public ImageAsset? Attachment {get;init;}
    public string Tracking {get;init;}="";
    public string SessionId {get;init;}="";
    public string CheckoutUrl {get;init;}="";
    public bool CanShip=>!TestPayment && Payment is "Manual" or "Paid";
}
public sealed class OrderStore(IWebHostEnvironment env,Store store,IConfiguration config,OrderAlerts alerts)
{
    readonly string folder=Path.Combine(env.ContentRootPath,"Data","Orders");
    readonly object gate=new();
    string Folder(Shop shop)=>shop==Shop.Products?folder:Path.Combine(folder,shop.ToString());
    string FileName(Shop shop,Guid id)=>Path.Combine(Folder(shop),id.ToString("N")+".json");
    Purchase? Read(Guid id){
        foreach(var shop in Shops.All){
            var file=FileName(shop,id);
            if(File.Exists(file))return JsonSerializer.Deserialize<Purchase>(File.ReadAllText(file));
        }
        return null;
    }
    void Write(Purchase order){
        Directory.CreateDirectory(Folder(order.Shop));
        var file=FileName(order.Shop,order.Id);
        File.WriteAllText(file+".tmp",JsonSerializer.Serialize(order,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(file+".tmp",file,true);
    }
    public List<Purchase> List(Shop shop){
        var folder=Folder(shop);
        lock(gate) return !Directory.Exists(folder)?[]:Directory.EnumerateFiles(folder,"*.json")
            .Select(f=>JsonSerializer.Deserialize<Purchase>(File.ReadAllText(f))!).Where(o=>o.Shop==shop).OrderByDescending(o=>o.Created).ToList();
    }
    public void SaveImage(Shop shop,Guid id,ImageAsset? image){
        lock(gate){
            var order=Read(id);
            if(order==null || order.Shop!=shop)throw new InvalidOperationException("Order unavailable.");
            Write(order with {Attachment=image});
        }
    }
    public void Update(Shop shop,Guid id,string state,string tracking,bool received){
        lock(gate){
            var o=Read(id);
            if(o==null || o.Shop!=shop || !o.CanShip || state is not ("New" or "Processing" or "Shipped" or "Delivered" or "Cancelled"))return;
            Write(o with {Shipping=state,Tracking=tracking.Trim(),Payment=received && o.Payment=="Manual"?"Paid":o.Payment});
        }
    }

    string Secret=>config["Stripe:SecretKey"]??"";
    string Hook=>config["Stripe:WebhookSecret"]??"";
    string Origin=>config["Stripe:PublicUrl"]?.TrimEnd('/')??"";
    public bool Ready=>Secret.StartsWith("sk_") && Hook.StartsWith("whsec_") &&
        Uri.TryCreate(Origin,UriKind.Absolute,out var uri) && (uri.Scheme=="https" || uri.IsLoopback && Secret.StartsWith("sk_test_"))
        && uri.AbsolutePath=="/" && uri.Query=="" && uri.Fragment=="";
    public bool TestMode=>Secret.StartsWith("sk_test_");
    SessionService Sessions=>new(new Stripe.StripeClient(Secret));

    public async Task<Purchase> Place(Shop shop,Guid id,Catalog displayed,Dictionary<Guid,int> basket,DeliveryAddress address,string path,DateTimeOffset quotedAt,Dictionary<Guid,List<FoodChoice>>? choices=null){
        if(!address.Valid || basket.Count is 0 or >100 || basket.Values.Any(q=>q is <1 or >99))
            throw new InvalidOperationException("Check your address, email and product quantities.");
        var saved=store.Read();
        var site=saved.For(shop);
        const string changed="The shop changed. Reload the page and review your basket.";
        if(site.StripeEnabled!=displayed.StripeEnabled || site.Currency!=displayed.Currency || (path!="/" && !saved.Pages.Any(p=>p.Path==path)))
            throw new InvalidOperationException(changed);
        var now=DateTimeOffset.UtcNow;
        var lines=new List<OrderLine>();
        foreach(var (key,qty) in basket){
            bool custom=shop==Shop.Food && key==PizzaPricing.CustomId;
            if(custom && (!saved.HasComposer() || site.IngredientPrices.Count==0 || choices?.GetValueOrDefault(key)==null))
                throw new InvalidOperationException(changed);
            var product=custom?site.Pizza.BaseProduct():site.Products.Find(p=>p.Id==key);
            if(product==null || !product.Matches(custom?displayed.Pizza.BaseProduct():displayed.Products.Find(p=>p.Id==key)) || product.Price<=0)
                throw new InvalidOperationException(changed);
            var selections=choices?.GetValueOrDefault(key);
            var priced=OrderLine.Build(product,qty,site,shop,now,selections);
            if(!priced.SequenceEqual(OrderLine.Build(product,qty,displayed,shop,now,selections)))
                throw new InvalidOperationException(changed);
            if(priced.Any(l=>l.Price<=0))throw new InvalidOperationException("Choose a different size or ingredients. Every dish must cost more than zero.");
            var line=priced[0];
            if(product.PriceAt(now)!=product.PriceAt(quotedAt))
                throw new InvalidOperationException("A campaign price changed. Review the updated total before checking out again.");
            if(line.VatRate is <0 or >100 || line.VatRate!=(product.VatRate??displayed.EffectiveVat(shop)))
                throw new InvalidOperationException(changed);
            lines.AddRange(priced);
        }
        if(lines.Count>100)throw new InvalidOperationException("Limit your order to 100 different items or variations.");
        var order=new Purchase(id,DateTimeOffset.UtcNow,address with {},lines,site.Currency,site.StripeEnabled?"Pending":"Manual"){Shop=shop,TestPayment=site.StripeEnabled && TestMode};
        if(site.StripeEnabled && (!Ready || order.Total>999999.99m))
            throw new InvalidOperationException("Online payment is unavailable for this order. Please contact the shop.");
        lock(gate){
            if(Read(id) is {} prior){
                if(prior.Shop!=shop || prior.Address!=address || !prior.Lines.SequenceEqual(lines) || prior.Currency!=site.Currency ||
                    prior.TestPayment!=order.TestPayment || prior.Payment!=order.Payment)throw new InvalidOperationException("This checkout has already been used. Review your basket.");
                order=prior;
            }else{
                Write(order);
                if(site.DiscordOrdersEnabled)alerts.Enqueue(order);
            }
        }
        if(!site.StripeEnabled || order.SessionId!="")return order;
        var options=new SessionCreateOptions{
            Metadata=new() {["shop"]=shop.ToString()},
            Mode="payment",CustomerEmail=address.Email,ClientReferenceId=id.ToString(),
            SuccessUrl=Origin+"/receipt/"+id+"?session_id={CHECKOUT_SESSION_ID}",
            CancelUrl=Origin+path+"?cancelled="+id,
            LineItems=lines.Select(l=>new SessionLineItemOptions{
                Quantity=l.Quantity,PriceData=new SessionLineItemPriceDataOptions{
                    Currency=order.Currency.ToLowerInvariant(),UnitAmount=decimal.ToInt64(l.Price*100),
                    ProductData=new SessionLineItemPriceDataProductDataOptions{Name=l.Name}
                }
            }).ToList()
        };
        var session=await Sessions.CreateAsync(options,new Stripe.RequestOptions{IdempotencyKey=id.ToString()});
        lock(gate){
            order=Read(id)! with {SessionId=session.Id,CheckoutUrl=session.Url};
            Write(order);
        }
        return order;
    }

    public Shop ReceiptShop(Guid id){
        lock(gate)return Read(id)!.Shop;
    }
    public async Task<bool> Verify(Guid id,string sessionId){
        lock(gate){
            var o=Read(id);
            if(o==null || string.IsNullOrEmpty(sessionId) || o.SessionId!=sessionId)return false;
            if(o.Payment=="Paid")return true;
        }
        return Reconcile(await Sessions.GetAsync(sessionId));
    }
    bool Reconcile(Session s,bool failed=false){
        if(!Guid.TryParse(s.ClientReferenceId,out var id))return false;
        lock(gate){
            var o=Read(id);
            if(o==null || o.SessionId!=s.Id || s.AmountTotal!=o.Total*100 ||
                !o.Currency.Equals(s.Currency,StringComparison.OrdinalIgnoreCase) || s.Livemode==o.TestPayment || TestMode!=o.TestPayment)return false;
            if(o.Payment=="Paid")return true;
            if(s.PaymentStatus=="paid"){
                Write(o with {Payment="Paid",CheckoutUrl=""});return true;
            }
            if(failed)Write(o with {Payment="Failed",CheckoutUrl=""});
            else if(s.Status=="expired")Write(o with {Payment="Expired",CheckoutUrl=""});
            return false;
        }
    }
    public async Task<IResult> Webhook(HttpRequest request){
        if(!Ready)return Results.BadRequest();
        using var reader=new StreamReader(request.Body);
        try{
            var ev=Stripe.EventUtility.ConstructEvent(await reader.ReadToEndAsync(),request.Headers["Stripe-Signature"],Hook,throwOnApiVersionMismatch:false);
            if(ev.Data.Object is Session s && ev.Type is "checkout.session.completed" or "checkout.session.async_payment_succeeded" or "checkout.session.expired" or "checkout.session.async_payment_failed")
                Reconcile(s,ev.Type=="checkout.session.async_payment_failed");
            return Results.Ok();
        }catch(Stripe.StripeException){return Results.BadRequest();}
    }
}
