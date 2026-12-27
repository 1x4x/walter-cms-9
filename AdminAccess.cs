using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace Walter;

public sealed class AdminAccess(IWebHostEnvironment env,IConfiguration config)
{
    readonly string file=Path.Combine(env.ContentRootPath,"Data","admin.hash");
    readonly PasswordHasher<AdminAccess> hasher=new();
    public static readonly TimeSpan Lifetime=TimeSpan.FromDays(365);
    readonly string sessions=Path.Combine(env.ContentRootPath,"Data","AdminSessions");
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

    // This stamp stays inside the encrypted authentication ticket. Changing the
    // configured password or replacing the local password hash invalidates it.
    string? CredentialStamp(){
        var secret=!string.IsNullOrWhiteSpace(configured) ? "config:"+configured :
            File.Exists(file) ? "local:"+File.ReadAllText(file) : null;
        return secret==null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
    }

    string? SessionFile(ClaimsPrincipal user)=>
        Guid.TryParseExact(user.FindFirstValue(ClaimTypes.Sid),"N",out var id)
            ? Path.Combine(sessions,id.ToString("N")+".session") : null;

    public ClaimsPrincipal Start(){
        var id=Guid.NewGuid().ToString("N");
        var stamp=CredentialStamp() ?? throw new InvalidOperationException("Admin password missing.");
        Directory.CreateDirectory(sessions);
        foreach(var old in Directory.EnumerateFiles(sessions,"*.session")){
            if(File.GetLastWriteTimeUtc(old)<DateTime.UtcNow-Lifetime)File.Delete(old);
        }
        File.WriteAllText(Path.Combine(sessions,id+".session"),"");
        return new(new ClaimsIdentity(new[]{new Claim(ClaimTypes.Name,"Administrator"),
            new Claim(ClaimTypes.Sid,id),new Claim("credential_stamp",stamp)},"Admin"));
    }

    public bool Valid(ClaimsPrincipal user,bool renew=false){
        if(SessionFile(user) is not string path || !File.Exists(path))return false;
        var last=File.GetLastWriteTimeUtc(path);
        var now=DateTime.UtcNow;
        if(last<now-Lifetime)return false;
        if(renew){
            if(CredentialStamp() is not string stamp || user.FindFirstValue("credential_stamp")!=stamp)return false;
            if(last<now.AddDays(-1))File.SetLastWriteTimeUtc(path,now);
        }
        return true;
    }
    public void End(ClaimsPrincipal user){
        if(SessionFile(user) is string path)File.Delete(path);
    }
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
