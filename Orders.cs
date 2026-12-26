using Stripe.Checkout;
using System.Text.Json;

namespace Walter;

public sealed record Product
{
    public Guid Id {get;init;}=Guid.NewGuid();
    public string Name {get;set;}="";
    public string Description {get;set;}="";
    public string Category {get;set;}="";
    public string Cover {get;set;}="";
    public decimal Price {get;set;}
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
public record OrderLine(Guid Id,string Name,decimal Price,int Quantity);
public record Purchase(Guid Id,DateTimeOffset Created,DeliveryAddress Address,List<OrderLine> Lines,string Currency,string Payment)
{
    public decimal Total=>Lines.Sum(l=>l.Price*l.Quantity);
    public string Number=>Id.ToString("N")[..10].ToUpperInvariant();
    public bool TestPayment {get;init;}
    public string Shipping {get;init;}="New";
    public string Tracking {get;init;}="";
    public string SessionId {get;init;}="";
    public string CheckoutUrl {get;init;}="";
    public bool CanShip=>!TestPayment && Payment is "Manual" or "Paid";
}
public sealed class OrderStore(IWebHostEnvironment env,Store store,IConfiguration config)
{
    readonly string folder=Path.Combine(env.ContentRootPath,"Data","Orders");
    readonly object gate=new();
    string FileName(Guid id)=>Path.Combine(folder,id.ToString("N")+".json");
    Purchase? Read(Guid id)=>File.Exists(FileName(id)) ? JsonSerializer.Deserialize<Purchase>(File.ReadAllText(FileName(id))) : null;
    void Write(Purchase order){
        Directory.CreateDirectory(folder);
        var file=FileName(order.Id);
        File.WriteAllText(file+".tmp",JsonSerializer.Serialize(order,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(file+".tmp",file,true);
    }
    public List<Purchase> List(){
        lock(gate) return !Directory.Exists(folder)?[]:Directory.EnumerateFiles(folder,"*.json")
            .Select(f=>JsonSerializer.Deserialize<Purchase>(File.ReadAllText(f))!).OrderByDescending(o=>o.Created).ToList();
    }
    public void Update(Guid id,string state,string tracking,bool received){
        lock(gate){
            var o=Read(id);
            if(o==null || !o.CanShip || state is not ("New" or "Processing" or "Shipped" or "Delivered" or "Cancelled"))return;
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

    public async Task<Purchase> Place(Guid id,Site displayed,Dictionary<Guid,int> basket,DeliveryAddress address,string path){
        if(!address.Valid || basket.Count is 0 or >100 || basket.Values.Any(q=>q is <1 or >99))
            throw new InvalidOperationException("Check your address, email and product quantities.");
        var site=store.Read();
        const string changed="The shop changed. Reload the page and review your basket.";
        if(site.StripeEnabled!=displayed.StripeEnabled || site.Currency!=displayed.Currency || !site.Pages.Any(p=>p.Path==path))
            throw new InvalidOperationException(changed);
        var lines=new List<OrderLine>();
        foreach(var (key,qty) in basket){
            var product=site.Products.Find(p=>p.Id==key);
            if(product==null || product!=displayed.Products.Find(p=>p.Id==key) || product.Price<=0)
                throw new InvalidOperationException(changed);
            lines.Add(new(key,product.Name,product.Price,qty));
        }
        var order=new Purchase(id,DateTimeOffset.UtcNow,address with {},lines,site.Currency,site.StripeEnabled?"Pending":"Manual"){TestPayment=site.StripeEnabled && TestMode};
        if(site.StripeEnabled && (!Ready || order.Total>999999.99m))
            throw new InvalidOperationException("Online payment is unavailable for this order. Please contact the shop.");
        lock(gate){
            if(Read(id) is {} prior){
                if(prior.Address!=address || !prior.Lines.SequenceEqual(lines) || prior.Currency!=site.Currency ||
                    prior.TestPayment!=order.TestPayment || prior.Payment!=order.Payment)throw new InvalidOperationException("This checkout has already been used. Review your basket.");
                order=prior;
            }else Write(order);
        }
        if(!site.StripeEnabled || order.SessionId!="")return order;
        var options=new SessionCreateOptions{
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
