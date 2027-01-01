using digioz.Portal.Dal;
using digioz.Portal.Dal.Services;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Utilities;
using digioz.Portal.Web.Data;
using digioz.Portal.Web.Logging;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using digioz.Portal.Web.Hubs;
using digioz.Portal.EmailProviders.Extensions;
using System.Net;
using digioz.Portal.PaymentProviders.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Configure DB logger provider from configuration (appsettings.json: DbLogger)
builder.Services.Configure<DbLoggerOptions>(builder.Configuration.GetSection("DbLogger"));
builder.Logging.AddDbLogger();

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(
    options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.SignIn.RequireConfirmedEmail = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(120);
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddRoles<IdentityRole>() // Add this line to enable roles
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Configure application cookie with security stamp validation
builder.Services.ConfigureApplicationCookie(options =>
{
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    
    // Validate security stamp to detect compromised/deleted accounts
    // This ensures deleted users are signed out quickly
    options.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
});

// Configure security stamp validator
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    // Validate security stamp every 30 minutes
    options.ValidationInterval = TimeSpan.FromMinutes(30);
});

// Admin authorization policy
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Administrator"));
});

// Data context for Portal tables
builder.Services.AddDbContext<digiozPortalContext>(options =>
    options.UseSqlServer(connectionString));

// Register Portal Services (scoped lifetime)
builder.Services.AddScoped<IAnnouncementService, AnnouncementService>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<IMailingListCampaignService, MailingListCampaignService>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IModuleService, ModuleService>();
builder.Services.AddScoped<IPictureAlbumService, PictureAlbumService>();
builder.Services.AddScoped<IMailingListSubscriberRelationService, MailingListSubscriberRelationService>();
builder.Services.AddScoped<IMailingListSubscriberService, MailingListSubscriberService>();
builder.Services.AddScoped<IAspNetRoleService, AspNetRoleService>();
builder.Services.AddScoped<IAspNetRoleClaimService, AspNetRoleClaimService>();
builder.Services.AddScoped<IAspNetUserService, AspNetUserService>();
builder.Services.AddScoped<IAspNetUserClaimService, AspNetUserClaimService>();
builder.Services.AddScoped<IAspNetUserRoleService, AspNetUserRoleService>();
builder.Services.AddScoped<IAspNetUserTokenService, AspNetUserTokenService>();
builder.Services.AddScoped<ICommentConfigService, CommentConfigService>();
builder.Services.AddScoped<ICommentLikeService, CommentLikeService>();
builder.Services.AddScoped<IConfigService, ConfigService>();
builder.Services.AddScoped<ILinkService, LinkService>();
builder.Services.AddScoped<ILinkCategoryService, LinkCategoryService>();
builder.Services.AddScoped<ILogService, LogService>();
builder.Services.AddScoped<IMailingListService, MailingListService>();
builder.Services.AddScoped<IMailingListCampaignRelationService, MailingListCampaignRelationService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IOrderDetailService, OrderDetailService>();
builder.Services.AddScoped<IPageService, PageService>();
builder.Services.AddScoped<IPictureService, PictureService>();
builder.Services.AddScoped<IPluginService, PluginService>();
builder.Services.AddScoped<IPollService, PollService>();
builder.Services.AddScoped<IPollAnswerService, PollAnswerService>();
builder.Services.AddScoped<IPollUsersVoteService, PollUsersVoteService>();
builder.Services.AddScoped<IPollVoteService, PollVoteService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IProductCategoryService, ProductCategoryService>();
builder.Services.AddScoped<IProductOptionService, ProductOptionService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IRssService, RssService>();
builder.Services.AddScoped<IShoppingCartService, ShoppingCartService>();
builder.Services.AddScoped<ISlideShowService, SlideShowService>();
builder.Services.AddScoped<IVideoService, VideoService>();
builder.Services.AddScoped<IVideoAlbumService, VideoAlbumService>();
builder.Services.AddScoped<IVisitorInfoService, VisitorInfoService>();
builder.Services.AddScoped<IVisitorSessionService, VisitorSessionService>();
builder.Services.AddScoped<IZoneService, ZoneService>();
builder.Services.AddScoped<IPrivateMessageService, PrivateMessageService>();
builder.Services.AddScoped<IThemeService, ThemeService>();
builder.Services.AddScoped<IGameService, GameService>();
builder.Services.AddScoped<IGameGenreService, GameGenreService>();
builder.Services.AddScoped<IPlatformService, PlatformService>();
builder.Services.AddScoped<IReviewService, ReviewService>();

// Register Web-specific services
builder.Services.AddScoped<LinkCheckerService>();
builder.Services.AddSingleton<digioz.Portal.Web.Services.IGameImageStorage, digioz.Portal.Web.Services.GameImageStorage>();
builder.Services.AddSingleton<digioz.Portal.Web.Services.BanManagementService>();
builder.Services.AddSingleton<RateLimitTrackingQueue>();
builder.Services.AddScoped<RateLimitService>();

// Register Dal cleanup service
builder.Services.AddScoped<digioz.Portal.Dal.Services.IBannedIpTrackingCleanupService, digioz.Portal.Dal.Services.BannedIpTrackingCleanupService>();

// Register background services
builder.Services.AddHostedService<RateLimitCleanupService>();
builder.Services.AddHostedService<RateLimitTrackingWriterService>();
builder.Services.Configure<DataRetentionOptions>(builder.Configuration.GetSection("DataRetention"));
builder.Services.AddHostedService<DataRetentionService>();

// Register Email Provider Services
builder.Services.AddEmailProviders();
builder.Services.AddScoped<IEmailNotificationService, EmailNotificationService>();

// Configure HttpClient for payment providers BEFORE registering payment providers
builder.Services.AddHttpClient<digioz.Portal.PaymentProviders.Providers.AuthorizeNetProvider>()
    .ConfigureHttpClient(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(30);
    });

builder.Services.AddHttpClient<digioz.Portal.PaymentProviders.Providers.PayPalProvider>()
    .ConfigureHttpClient(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(30);
    });

// Add payment providers configuration
builder.Services.AddPaymentProviders(paymentProviderBuilder =>
{
    var configuration = builder.Configuration;

    var authNetConfig = configuration.GetSection("PaymentProviders:AuthorizeNet");
    if (authNetConfig.Exists())
    {
        paymentProviderBuilder.ConfigureProvider("AuthorizeNet", config =>
        {
            config.ApiKey = authNetConfig["ApiKey"];
            config.ApiSecret = authNetConfig["ApiSecret"];
            config.IsTestMode = authNetConfig.GetValue<bool>("IsTestMode");
        });
    }

    var paypalConfig = configuration.GetSection("PaymentProviders:PayPal");
    if (paypalConfig.Exists())
    {
        paymentProviderBuilder.ConfigureProvider("PayPal", config =>
        {
            // REST: map ClientId/ClientSecret into generic fields
            config.ApiKey = paypalConfig["ClientId"];       // ClientId
            config.ApiSecret = paypalConfig["ClientSecret"]; // ClientSecret
            config.IsTestMode = paypalConfig.GetValue<bool>("IsTestMode");
        });
    }
});

builder.Services.AddMemoryCache();

// Recaptcha verification needs HttpClient
builder.Services.AddHttpClient();

// Configure named HttpClient for LinkChecker with proper settings
builder.Services.AddHttpClient("LinkChecker", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false, // Don't follow redirects automatically
    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
});

// Add HttpContextAccessor for accessing HttpContext in view components
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentProfileProvider, CurrentProfileProvider>();

// Session for capturing SessionId in visitor logs
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    var sessionConfig = builder.Configuration.GetSection("Session");
    var cookieName = sessionConfig["CookieName"] ?? ".digiozPortal.Session";
    var timeoutMinutes = int.TryParse(sessionConfig["IdleTimeoutMinutes"], out var minutes) ? minutes : 20;
    
    options.IdleTimeout = TimeSpan.FromMinutes(timeoutMinutes);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = cookieName;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.None; // Allow HTTP in development
});

// Helpers: wire CommentsHelper with delegates to avoid Utilities->Dal reference.
// Config lists are small and change rarely, so they are cached briefly.
builder.Services.AddScoped<ICommentsHelper>(sp =>
{
    var configSvc = sp.GetRequiredService<IConfigService>();
    var commentConfigSvc = sp.GetRequiredService<ICommentConfigService>();
    var cache = sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>();
    var cacheOptions = new Microsoft.Extensions.Caching.Memory.MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(5) };
    return new CommentsHelper(
        () => cache.GetOrCreate(CacheKeys.CommentsHelperConfigs, e => { e.SetOptions(cacheOptions); return configSvc.GetAll(); })!,
        () => cache.GetOrCreate(CacheKeys.CommentsHelperCommentConfigs, e => { e.SetOptions(cacheOptions); return commentConfigSvc.GetAll(); })!);
});

// UserHelper registration (delegate resolves a single user id via IAspNetUserService)
builder.Services.AddScoped<IUserHelper>(sp =>
{
    var userSvc = sp.GetRequiredService<IAspNetUserService>();
    return new UserHelper(email => userSvc.GetIdByEmail(email));
});

// Razor Pages with convention to authorize entire Admin area
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeAreaFolder("Admin", "/", "AdminOnly");
});

// Visitor logging for all Razor Pages
builder.Services.AddVisitorInfoLogging();

// SignalR registration
builder.Services.AddSignalR();

builder.Services.AddScoped<IPayPalRedirectService, PayPalRedirectService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error");
}

// Ensure databases are created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    
    try
    {
        // Identity DB
        var identityContext = services.GetRequiredService<ApplicationDbContext>();
        // Index builds on large tables can exceed the default 30 second command timeout
        identityContext.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
        identityContext.Database.Migrate();

        // Main portal DB (digiozPortalContext)
        // EnsureCreated builds the full model and probes the schema on every start,
        // so only run it when the portal tables have not been created yet.
        // On a fresh deployment the database itself may not exist, so probe
        // connectivity first; querying INFORMATION_SCHEMA against a missing
        // database would throw and prevent startup.
        var portalContext = services.GetRequiredService<digiozPortalContext>();
        var portalTablesExist = portalContext.Database.CanConnect()
            && portalContext.Database
                .SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Config'")
                .AsEnumerable()
                .FirstOrDefault() > 0;
        if (!portalTablesExist)
        {
            portalContext.Database.EnsureCreated();
        }
        else
        {
            // EnsureCreated does nothing on an existing database, so model-only schema
            // additions must be applied explicitly. Create the VisitorSession SessionId
            // index idempotently so previously deployed databases pick it up.
            portalContext.Database.ExecuteSqlRaw(@"
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'VisitorSession')
BEGIN
    -- SessionId was historically nvarchar(max), which cannot be an index key column.
    IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'VisitorSession' AND COLUMN_NAME = 'SessionId'
                 AND CHARACTER_MAXIMUM_LENGTH = -1)
    BEGIN
        ALTER TABLE [dbo].[VisitorSession] ALTER COLUMN [SessionId] nvarchar(450) NULL;
    END

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_VisitorSession_SessionId' AND object_id = OBJECT_ID('dbo.VisitorSession'))
    BEGIN
        CREATE INDEX [IX_VisitorSession_SessionId] ON [dbo].[VisitorSession] ([SessionId]);
    END
END");
        }
    }
    catch (SqlException ex)
    {
        var message = "FATAL: SQL Server error occurred during database initialization. Application cannot start.";
        logger.LogCritical(ex, message);
        StartupFileLogger.LogCritical(ex, message);
        throw;
    }
    catch (DbUpdateException ex)
    {
        var message = "FATAL: Database update error occurred during initialization. Application cannot start.";
        logger.LogCritical(ex, message);
        StartupFileLogger.LogCritical(ex, message);
        throw;
    }
    catch (InvalidOperationException ex)
    {
        var message = "FATAL: Configuration error occurred during database initialization. Application cannot start.";
        logger.LogCritical(ex, message);
        StartupFileLogger.LogCritical(ex, message);
        throw;
    }
    catch (Exception ex)
    {
        var message = "FATAL: Unexpected error occurred during database initialization. Application cannot start.";
        logger.LogCritical(ex, message);
        StartupFileLogger.LogCritical(ex, message);
        throw;
    }
}

app.UseSession();

// Use traditional static files middleware without fingerprinting
// This allows direct file replacement on the server without cache-busting hashes
app.UseStaticFiles();

app.UseRouting();

// Rate limiting middleware - tracks requests and enforces limits
app.UseMiddleware<digioz.Portal.Web.Middleware.RateLimitingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

// Map API controllers with attribute routing
app.MapControllers();

// Remove MapStaticAssets() and use traditional MapRazorPages()
app.MapRazorPages();

// Map ChatHub endpoint
app.MapHub<ChatHub>("/chatHub");

app.Run();
