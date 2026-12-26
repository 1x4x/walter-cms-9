using System.Text.Json;
namespace Walter;

public sealed record ContactContent
{
    public string Heading {get;set;}="Get In Touch";
    public string Subtitle {get;set;}="Have a project in mind? Let's talk";
    public string Email {get;set;}="robert@walters.nu";
    public string GitHub {get;set;}="https://github.com/1x4x/";
    public bool UseSiteAccent {get;set;}
    internal bool Valid => !string.IsNullOrWhiteSpace(Heading)
        && System.Net.Mail.MailAddress.TryCreate(Email,out var mail) && mail.Address==Email
        && Email.IndexOfAny(['?', '#', '%', '\r', '\n'])<0
        && Uri.TryCreate(GitHub,UriKind.Absolute,out var link) && link.Scheme=="https"
        && link.Host=="github.com" && link.UserInfo=="";
}

public sealed class ContactDelivery(IWebHostEnvironment env,IConfiguration config) : IDisposable
{
    private readonly HttpClient client=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(10)};
    public bool UsesDiscord => !string.IsNullOrWhiteSpace(config["Contact:DiscordWebhook"]);

    public async Task<bool> SendAsync(string name,string reply,string message)
    {
        try
        {
            if(UsesDiscord)
            {
                if(!Uri.TryCreate(config["Contact:DiscordWebhook"],UriKind.Absolute,out var url)
                    || url.Scheme!="https" || url.Host!="discord.com" || !url.IsDefaultPort
                    || !url.AbsolutePath.StartsWith("/api/webhooks/",StringComparison.Ordinal))return false;
                var payload=new {
                    allowed_mentions=new {parse=Array.Empty<string>()},
                    embeds=new[]{new {title="New contact form submission",fields=new[]{
                        new {name="Name",value=name},new {name="Email / Phone",value=reply}
                    },description=message}}
                };
                using var response=await client.PostAsJsonAsync(url,payload);
                return response.IsSuccessStatusCode;
            }
            var directory=Path.Combine(env.ContentRootPath,"Data","Messages");
            Directory.CreateDirectory(directory);
            var received=DateTimeOffset.UtcNow;
            var path=Path.Combine(directory,$"{received:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.json");
            await File.WriteAllTextAsync(path,JsonSerializer.Serialize(new {received,name,reply,message},new JsonSerializerOptions{WriteIndented=true}));
            return true;
        }
        catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException){return false;}
    }
    public void Dispose()=>client.Dispose();
}
