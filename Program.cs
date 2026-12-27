using Microsoft.AspNetCore.RateLimiting;
using Walter;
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
builder.Services.AddSingleton<AdminAccess>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler,AdminCircuit>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication("Admin").AddCookie("Admin",options=>{
    options.Cookie.Name="Walter.Admin";
    options.SlidingExpiration=true;
    options.Events.OnValidatePrincipal=ctx=>{
        if(!ctx.HttpContext.RequestServices.GetRequiredService<AdminAccess>().Valid(ctx.Principal!,renew:true))
            ctx.RejectPrincipal();
        return Task.CompletedTask;
    };
    options.LoginPath="/login";
    options.Cookie.SameSite=SameSiteMode.Strict;
    options.Cookie.HttpOnly=true;
    options.ExpireTimeSpan=AdminAccess.Lifetime;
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
var access=app.Services.GetRequiredService<AdminAccess>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (ctx,next)=>{
    if(ctx.Request.Path=="/login" && ctx.User.Identity?.IsAuthenticated==true){
        ctx.Response.Redirect("/admin");
        return;
    }
    await next();
});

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
    if(!access.CanSignIn(ctx))return Results.Forbid();
    var form=await ctx.Request.ReadFormAsync();
    var password=form["password"].ToString();
    if(form.ContainsKey("setup")){
        if(password.Length is <12 or >256 || string.IsNullOrWhiteSpace(password) || password!=form["confirm"].ToString()
            || !access.Create(ctx,password))return Results.Redirect("/login?failed=1");
    }
    if(!access.Verify(password)){
        await Task.Delay(1000);
        return Results.Redirect("/login?failed=1");
    }
    await ctx.SignInAsync("Admin",access.Start(),new AuthenticationProperties{IsPersistent=true});
    return Results.Redirect("/admin");
}).RequireRateLimiting("signin");
app.MapPost("/admin/signout",async (HttpContext ctx,Microsoft.AspNetCore.Antiforgery.IAntiforgery csrf)=>{
    if(!await csrf.IsRequestValidAsync(ctx))return Results.BadRequest();
    access.End(ctx.User);
    await ctx.SignOutAsync("Admin");
    return Results.Redirect("/");
});
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
