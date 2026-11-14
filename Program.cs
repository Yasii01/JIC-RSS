



using JicRss.Data;
using JicRss.Support;
using JicRss.Support.Exceptions;
using JicRss.Support.Http;
using JicRss.Support.Mail;
using JicRss.Support.Middleware;
using JicRss.Support.Providers;
using JicRss.Support.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;


builder.Services.Configure<JicRssOptions>(config.GetSection(JicRssOptions.Section));
Php.Configuration = config;                                       
Hash.Rounds = config.GetValue("Hashing:Bcrypt:Rounds", 12);       
Clock.Zone = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "Arab Standard Time" : config["App:Timezone"] ?? "Asia/Riyadh");   


builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(config.GetConnectionString("DefaultConnection")));


builder.Services.AddScoped<RequestNumberService>();
builder.Services.AddScoped<StatusService>();
builder.Services.AddScoped<DecisionService>();
builder.Services.AddScoped<QueueService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<RequestService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<Mailer>();                              
builder.Services.AddScoped<RedirectIfAuthenticated>();             


builder.Services.AddMemoryCache();                                 
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(config.GetValue("Session:LifetimeMinutes", 15));
    o.Cookie.HttpOnly = true;                                      
    o.Cookie.SameSite = SameSiteMode.Lax;                          
    o.Cookie.Name = "jic_rss_session";                             
});
builder.Services.AddHttpContextAccessor();


AppServiceProvider.Register(builder);
AuthServiceProvider.Boot(builder);          
RouteServiceProvider.Boot(builder);         
EventServiceProvider.Boot();


builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        Authenticate.Configure(o);                                 
        o.Cookie.Name = "jic_rss_auth";
        o.Cookie.HttpOnly = true;
        o.ExpireTimeSpan = TimeSpan.FromMinutes(config.GetValue("Session:LifetimeMinutes", 15));   
        o.SlidingExpiration = true;
    });


builder.Services.AddAntiforgery(o => o.HeaderName = VerifyCsrfToken.HeaderName);


builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(VerifyCsrfToken.Filter());                       
    o.Filters.Add<TrimStrings>();                                  
    o.Filters.Add<AppServiceProvider.ViewComposerFilter>();        
    
}).AddRazorRuntimeCompilation();                                   


builder.Services.AddExceptionHandler<Handler>();
builder.Services.AddProblemDetails();


builder.Services.Configure<ForwardedHeadersOptions>(TrustProxies.Configure);
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));   


builder.Services.AddDataProtection();


var app = builder.Build();

if (app.Environment.IsDevelopment()) app.UseDeveloperExceptionPage();   
else app.UseExceptionHandler();

Kernel.UseGlobalMiddleware(app);                                        
app.UseHttpMethodOverride(new HttpMethodOverrideOptions { FormFieldName = "_method" });   
Kernel.UseWebGroup(app);                                                




RouteServiceProvider.MapRoutes(app);                                    
BroadcastServiceProvider.Boot(app);                                     
JicRss.Support.Console.Kernel.Commands();                               
AppServiceProvider.Boot(app);


app.Lifetime.ApplicationStarted.Register(() =>
{
    foreach (var e in app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
    {
        var name = e.Metadata.GetMetadata<IRouteNameMetadata>()?.RouteName;
        if (name != null)
            Php.RouteParameterNames[name] = e.RoutePattern.Parameters.Select(p => p.Name).ToArray();
    }
});


using (var scope = app.Services.CreateScope())
    DbSeeder.Run(scope.ServiceProvider.GetRequiredService<AppDbContext>());

app.Run();
