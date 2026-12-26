using System.Threading.Channels;
using System.Text.RegularExpressions;

namespace Walter;

public sealed class OrderAlerts(IWebHostEnvironment env, IConfiguration config, ILogger<OrderAlerts> log)
    : BackgroundService
{
    readonly object gate=new();
    readonly Channel<(Shop shop,string number,Uri url,string summary)> queue=
        Channel.CreateBounded<(Shop,string,Uri,string)>(256);

    string FileName(Shop shop)=>Path.Combine(env.ContentRootPath,"Data","Webhooks",shop+".txt");
    string? EnvironmentUrl(Shop shop)=>config[$"Orders:{shop}:DiscordWebhook"];
    public bool Managed(Shop shop)=>!string.IsNullOrWhiteSpace(EnvironmentUrl(shop));

    static Uri? Parse(string? value){
        if(!Uri.TryCreate(value?.Trim(),UriKind.Absolute,out var uri) ||
           uri.Scheme!="https" || uri.Host!="discord.com" || !uri.IsDefaultPort ||
           uri.UserInfo!="" || uri.Fragment!="" || uri.Query!="" ||
           !Regex.IsMatch(uri.AbsolutePath,@"^/api/(v[0-9]+/)?webhooks/[0-9]+/[a-zA-Z0-9_-]+/?$"))return null;
        return uri;
    }

    Uri? Destination(Shop shop){
        if(Managed(shop))return Parse(EnvironmentUrl(shop));
        lock(gate){
            var file=FileName(shop);
            try{return File.Exists(file)?Parse(File.ReadAllText(file)):null;}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){return null;}
        }
    }

    public bool Configured(Shop shop)=>Destination(shop)!=null;

    public string? Configure(Shop shop,string? input){
        if(Managed(shop))return "This webhook is managed by the server.";
        var uri=Parse(input);
        if(input!=null && uri==null)return "Enter a Discord webhook URL copied from the channel settings.";
        lock(gate){
            try{
                var file=FileName(shop);
                if(uri==null)File.Delete(file);
                else{
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    File.WriteAllText(file+".tmp",uri.AbsoluteUri);
                    File.Move(file+".tmp",file,true);
                }
                return null;
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){
                return "Could not update the webhook. Check Data folder permissions.";
            }
        }
    }

    public void Enqueue(Purchase order){
        var uri=Destination(order.Shop);
        var payment=order.Payment=="Manual"?"Manual payment outstanding":"Stripe payment pending";
        var summary=$"{order.Lines.Sum(l=>l.Quantity)} item(s) · {order.Total:0.00} {order.Currency} · {payment}";
        if(order.TestPayment)summary="TEST ORDER · "+summary;
        if(uri==null || !queue.Writer.TryWrite((order.Shop,order.Number,uri,summary)))
            log.LogWarning("Discord notification unavailable for {Shop} order {Number}",order.Shop,order.Number);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken){
        using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(8)};
        await foreach(var alert in queue.Reader.ReadAllAsync(stoppingToken)){
            var payload=new {
                allowed_mentions=new {parse=Array.Empty<string>()},
                embeds=new[]{new {title=$"New {alert.shop.Label()} order #{alert.number}",description=alert.summary}}
            };
            try{
                using var response=await client.PostAsJsonAsync(alert.url,payload,stoppingToken);
                if(response.IsSuccessStatusCode)continue;
            }catch(Exception e) when(e is HttpRequestException or OperationCanceledException or IOException){}
            log.LogWarning("Discord notification failed for {Shop} order {Number}",alert.shop,alert.number);
        }
    }
}
