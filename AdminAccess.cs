using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;

namespace Walter;

public sealed class AdminAccess(IWebHostEnvironment env,IConfiguration config) : IDisposable
{
    readonly string file=Path.Combine(env.ContentRootPath,"Data","admin.hash");
    readonly PasswordHasher<AdminAccess> hasher=new();
    readonly MemoryCache sessions=new(new MemoryCacheOptions());
    readonly string? configured=config["Admin:Password"];
    readonly bool localSetup=env.IsDevelopment() || config.GetValue<bool>("Admin:AllowLocalSetup");
    public bool Configured=>!string.IsNullOrWhiteSpace(configured) || File.Exists(file);

    static bool Local(HttpContext ctx)=>
        ctx.Connection.RemoteIpAddress is {} ip && IPAddress.IsLoopback(ip)
        && ctx.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]"
        && !ctx.Request.Headers.ContainsKey("X-Forwarded-For")
        && !ctx.Request.Headers.ContainsKey("Forwarded");
    public bool CanSignIn(HttpContext ctx)=>ctx.Request.IsHttps || (localSetup && Local(ctx));
    public bool CanCreate(HttpContext ctx)=>localSetup && Local(ctx) && !Configured;
    public bool Create(HttpContext ctx,string password){
        if(!CanCreate(ctx))return false;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var hash=hasher.HashPassword(this,password);
        try{
            using var writer=new StreamWriter(new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None));
            writer.Write(hash);
            return true;
        }catch(IOException) when(File.Exists(file)){return false;}
    }
    public bool Verify(string password){
        if(string.IsNullOrWhiteSpace(password))return false;
        if(!string.IsNullOrWhiteSpace(configured))
            return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(configured),System.Text.Encoding.UTF8.GetBytes(password));
        return File.Exists(file) && hasher.VerifyHashedPassword(this,File.ReadAllText(file),password)
            !=PasswordVerificationResult.Failed;
    }

    public ClaimsPrincipal Start(){
        var id=Guid.NewGuid().ToString("N");
        sessions.Set(id,true,TimeSpan.FromHours(8));
        return new(new ClaimsIdentity(new[]{new Claim(ClaimTypes.Name,"Administrator"),new Claim(ClaimTypes.Sid,id)},"Admin"));
    }
    public bool Valid(ClaimsPrincipal user)=>user.FindFirstValue(ClaimTypes.Sid) is string id && sessions.TryGetValue(id,out _);
    public void End(ClaimsPrincipal user){
        if(user.FindFirstValue(ClaimTypes.Sid) is string id)sessions.Remove(id);
    }
    public void Dispose()=>sessions.Dispose();
}

// A Blazor tab can remain connected after sign-out in another tab.
public sealed class AdminCircuit(AuthenticationStateProvider state,AdminAccess access,
    Microsoft.AspNetCore.Components.NavigationManager nav) : CircuitHandler
{
    public override Func<CircuitInboundActivityContext,Task> CreateInboundActivityHandler(
        Func<CircuitInboundActivityContext,Task> next)=>async context=>{
        var user=(await state.GetAuthenticationStateAsync()).User;
        if(user.Identity?.IsAuthenticated==true && !access.Valid(user)){
            nav.NavigateTo(nav.Uri,forceLoad:true);
            return;
        }
        await next(context);
    };
}
