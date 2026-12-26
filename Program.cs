using Microsoft.AspNetCore.RateLimiting;
using Walter;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Walter.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.WebHost.UseStaticWebAssets();
builder.Services.AddSingleton<Walter.Store>();
builder.Services.AddSingleton<Walter.ContactDelivery>();
builder.Services.AddSingleton<OrderAlerts>();
builder.Services.AddHostedService(sp=>sp.GetRequiredService<OrderAlerts>());
builder.Services.AddSingleton<OrderStore>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication("Admin").AddCookie("Admin",options=>{
    options.LoginPath="/login";
    options.Cookie.SameSite=SameSiteMode.Strict;
    options.Cookie.HttpOnly=true;
    options.ExpireTimeSpan=TimeSpan.FromHours(8);
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options=>{
    options.RejectionStatusCode=429;
    options.AddFixedWindowLimiter("signin",limit=>{
        limit.PermitLimit=10;
        limit.Window=TimeSpan.FromMinutes(1);
    });
});
var app = builder.Build();
var password=app.Configuration["Admin:Password"];
ClaimsPrincipal Admin()=>new(new ClaimsIdentity(new[]{new Claim(ClaimTypes.Name,"Administrator")},"Admin"));
app.UseRateLimiter();
app.UseAuthentication();
app.Use(async (ctx,next)=>{
    var ip=ctx.Connection.RemoteIpAddress;
    if(string.IsNullOrEmpty(password) && ip!=null && System.Net.IPAddress.IsLoopback(ip)
        && ctx.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]" &&
        !ctx.Request.Headers.ContainsKey("X-Forwarded-For"))
        ctx.User=Admin();
    await next();
});
app.UseAuthorization();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);


app.UseAntiforgery();

app.MapPost("/stripe/webhook",(HttpRequest request,OrderStore orders)=>orders.Webhook(request));
app.MapPost("/admin/signin",async (HttpContext ctx,Microsoft.AspNetCore.Antiforgery.IAntiforgery csrf)=>{
    if(!await csrf.IsRequestValidAsync(ctx))return Results.BadRequest();
    var form=await ctx.Request.ReadFormAsync();
    if(string.IsNullOrWhiteSpace(password) || !ctx.Request.IsHttps ||
       !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
           System.Text.Encoding.UTF8.GetBytes(password),System.Text.Encoding.UTF8.GetBytes(form["password"].ToString()))){
        await Task.Delay(1000);
        return Results.Redirect("/login?failed=1");
    }
    await ctx.SignInAsync("Admin",Admin());
    return Results.Redirect("/");
}).RequireRateLimiting("signin");
app.MapPost("/admin/signout",async (HttpContext ctx,Microsoft.AspNetCore.Antiforgery.IAntiforgery csrf)=>{
    if(!await csrf.IsRequestValidAsync(ctx))return Results.BadRequest();
    await ctx.SignOutAsync("Admin");
    return Results.Redirect("/login");
});
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
