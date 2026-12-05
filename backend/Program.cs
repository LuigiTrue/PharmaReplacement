using Microsoft.AspNetCore.Mvc;
using RepyPharma.Api;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RepyPharma.Data;
using RepyPharma.Domain.Entities;
using RepyPharma.Infrastructure.Identity;
using RepyPharma.Services.Implementatios;
using RepyPharma.Services.Import;
using RepyPharma.Infrastructure.Json;
using RepyPharma.Services.Import.Interfaces;
using RepyPharma.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddControllers(o => o.Filters.Add<CsrfFilter>());
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SupportNonNullableReferenceTypes();
    o.AddSecurityDefinition("Identity", new() { Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        In = Microsoft.OpenApi.Models.ParameterLocation.Cookie, Name = ".AspNetCore.Identity.Application" });
    o.OperationFilter<ApiOperationFilter>();
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = "X-CSRF-TOKEN";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});
builder.Services.AddDbContextFactory<AppDbContext>(options =>
{
    options.UseNpgsql(DatabaseConnectionString.GetRequired(builder.Configuration, builder.Environment.EnvironmentName));
});
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    options.Events.OnValidatePrincipal = SessionValidation.ValidateAsync;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Access.ReadModules, p => p.RequireRole(AuthRoles.All));
    options.AddPolicy(Access.EditOperations, p => p.RequireRole(AuthRoles.Admin, AuthRoles.Farmacia, AuthRoles.Almoxarifado));
});
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Application services
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPurchaseRequestService, RepyPharma.Services.Purchasing.PurchaseRequestService>();
builder.Services.AddScoped<IDanfeService, DanfeService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<IQuotationService, QuotationService>();
builder.Services.AddScoped<IStockJsonService, StockJsonService>();

builder.Services.AddScoped<IUserSettingsService, UserSettingsService>();
builder.Services.AddScoped<IJsonImportService, JsonImportService>();

// Consultas, análises e importadores.
builder.Services.AddScoped<IStockConsumptionQueryService, StockConsumptionQueryService>();
builder.Services.AddScoped<IStockExpiryRiskService, StockExpiryRiskService>();
builder.Services.AddScoped<IStockTransferQueryService, StockTransferQueryService>();
builder.Services.AddScoped<IConsumptionAnalysisService, ConsumptionAnalysisService>();
builder.Services.AddScoped<IItemCatalogService, ItemCatalogService>();
builder.Services.AddScoped<IExecutiveInventory, ExecutiveInventory>();
builder.Services.AddScoped<IAbcConsumptionDashboard, AbcConsumptionDashboard>();
builder.Services.AddScoped<IAbcClassificationService, AbcClassificationService>();
builder.Services.AddScoped<IXyzCriticalityService, XyzCriticalityService>();
builder.Services.AddScoped<IConsumptionForecastService, ConsumptionForecastService>();
builder.Services.AddScoped<IInventoryAnalysisService, InventoryAnalysisService>();
builder.Services.AddScoped<IPurchasePlanningService, PurchasePlanningService>();
builder.Services.AddScoped<IConsumptionDataQualityService, ConsumptionDataQualityService>();
builder.Services.AddOptions<ConsumptionReportsImportOptions>()
    .Bind(builder.Configuration.GetSection("ConsumptionReportsImport"))
    .Validate(o => o.PreviewLifetimeMinutes > 0 && o.MaximumFileSize > 0,
        "A validade da prévia e o tamanho dos arquivos devem ser positivos.")
    .ValidateOnStart();
builder.Services.AddSingleton<ISectorConsumptionImportService, SectorConsumptionImportService>();
builder.Services.AddSingleton<IConsumptionImportService, ConsumptionImportService>();
builder.Services.AddSingleton<IStockEntryImportService, StockEntryImportService>();
builder.Services.AddSingleton<IMonthlyPriceImportService, MonthlyPriceImportService>();
builder.Services.AddScoped<IConsumptionAggregationService, ConsumptionAggregationService>();

builder.Services.AddScoped<PdfStorageService>();
builder.Services.AddScoped<PdfParserService>();
builder.Services.AddScoped<StockMirrorImport>();
builder.Services.AddScoped<MonthlyReports>();
builder.Services.AddScoped<RepyPharma.Services.Purchasing.PurchaseWorkflow>();

var app = builder.Build();
app.UseForwardedHeaders();
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
    app.UseHsts();

app.UseStatusCodePages();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger(o => o.RouteTemplate = "openapi/{documentName}.json");
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "RepyPharma v1"));
}
app.MapControllers();
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");
app.Run();

public partial class Program { }
