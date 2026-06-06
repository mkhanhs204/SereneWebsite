using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.StaticFiles;
using System.Diagnostics;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace SereneWebAPI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ==========================================
            // 1. DATABASE CONFIGURATION
            // ==========================================
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured. Set it with User Secrets or an environment variable.");

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorNumbersToAdd: null);
                }));

            // ==========================================
            // 2. MVC & RAZOR PAGES CONFIGURATION
            // ==========================================
            builder.Services.AddControllersWithViews();
            builder.Services.AddRazorPages();
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy("LoginPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(5),
                            QueueLimit = 0
                        }));

                options.AddPolicy("EmailPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 3,
                            Window = TimeSpan.FromMinutes(15),
                            QueueLimit = 0
                        }));

                options.AddPolicy("TryOnPolicy", httpContext =>
                {
                    var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
                    var key = !string.IsNullOrWhiteSpace(userId)
                        ? $"user:{userId}"
                        : $"ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

                    return RateLimitPartition.GetFixedWindowLimiter(
                        key,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromDays(1),
                            QueueLimit = 0
                        });
                });
            });

            // ==========================================
            // 3. COOKIE AUTHENTICATION
            // ==========================================
            const string externalCookieScheme = "SereneExternal";

            var authBuilder = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme);

            authBuilder
                .AddCookie(options =>
                {
                    options.LoginPath = "/Account/Login";
                    options.LogoutPath = "/Account/Logout";
                    options.AccessDeniedPath = "/Account/AccessDenied";
                    options.Cookie.Name = "SereneWebAuth";
                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = true;
                    options.Events = new CookieAuthenticationEvents
                    {
                        OnValidatePrincipal = async context =>
                        {
                            var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                            if (!int.TryParse(userIdValue, out var userId))
                            {
                                context.RejectPrincipal();
                                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                                return;
                            }

                            var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                            var user = await dbContext.Users
                                .AsNoTracking()
                                .FirstOrDefaultAsync(u => u.UserId == userId);

                            var securityStamp = context.Principal?.FindFirstValue("SecurityStamp");
                            var role = context.Principal?.FindFirstValue(ClaimTypes.Role);

                            if (user == null || !user.IsActive || user.SecurityStamp != securityStamp || user.Role.ToString() != role)
                            {
                                context.RejectPrincipal();
                                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                            }
                        }
                    };
                })
                .AddCookie(externalCookieScheme, options =>
                {
                    options.Cookie.Name = "SereneExternalAuth";
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                    options.SlidingExpiration = false;
                });

            var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
            var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

            if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
            {
                authBuilder.AddGoogle(options =>
                {
                    options.ClientId = googleClientId;
                    options.ClientSecret = googleClientSecret;
                    options.SignInScheme = externalCookieScheme;
                    options.CallbackPath = builder.Configuration["Authentication:Google:CallbackPath"] ?? "/signin-google";
                    options.SaveTokens = false;
                    options.ClaimActions.MapJsonKey("urn:google:picture", "picture", "url");
                });
            }

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
                options.AddPolicy("StaffOrAdmin", policy => policy.RequireRole("Admin", "Staff"));
                options.AddPolicy("CustomerOnly", policy => policy.RequireRole("Customer"));
            });

            // ==========================================
            // 4. DEPENDENCY INJECTION
            // ==========================================
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddHttpClient();
            
            // Register Services
            builder.Services.AddScoped<Services.Interfaces.IAuthService, Services.Implementations.AuthService>();
            builder.Services.AddScoped<Services.Interfaces.IProductService, Services.Implementations.ProductService>();
            builder.Services.AddScoped<Services.Interfaces.ICartService, Services.Implementations.CartService>();
            builder.Services.AddScoped<Services.Interfaces.IOrderService, Services.Implementations.OrderService>();
            builder.Services.AddScoped<Services.Interfaces.IAdminUserService, Services.Implementations.AdminUserService>();
            builder.Services.AddScoped<Services.Interfaces.IManagerProductService, Services.Implementations.ManagerProductService>();
            builder.Services.AddScoped<Services.Interfaces.ICouponManagementService, Services.Implementations.CouponManagementService>();
            builder.Services.AddScoped<Services.Interfaces.IManagerOrderService, Services.Implementations.ManagerOrderService>();
            builder.Services.AddScoped<Services.Interfaces.IManagerCustomerService, Services.Implementations.ManagerCustomerService>();
            builder.Services.AddScoped<Services.Interfaces.IManagerDashboardService, Services.Implementations.ManagerDashboardService>();
            builder.Services.AddScoped<Services.Interfaces.IReviewModerationService, Services.Implementations.ReviewModerationService>();
            builder.Services.AddScoped<Services.Interfaces.IEmailService, Services.Implementations.SmtpEmailService>();
            builder.Services.AddScoped<Services.Interfaces.IVnPayService, Services.Implementations.VnPayService>();
            builder.Services.AddScoped<Services.Interfaces.IFitAnalysisService, Services.Implementations.FitAnalysisService>();
            builder.Services.AddScoped<Services.Interfaces.IFittingRoomSessionService, Services.Implementations.FittingRoomSessionService>();
            builder.Services.AddScoped<Services.Interfaces.IFitFeedbackService, Services.Implementations.FitFeedbackService>();
            builder.Services.AddScoped<Services.Interfaces.IAiAdvisorContextBuilder, Services.Implementations.AiAdvisorContextBuilder>();
            builder.Services.AddScoped<Services.Interfaces.IAiChatProvider, Services.Implementations.OpenAiChatProvider>();
            builder.Services.AddScoped<Services.Interfaces.IAiAdvisorService, Services.Implementations.AiAdvisorService>();
            builder.Services.AddScoped<Services.Interfaces.IProduct3DAssetService, Services.Implementations.Product3DAssetService>();
            builder.Services.AddScoped<Services.Interfaces.ITryOn3DAssetService, Services.Implementations.TryOn3DAssetService>();
            var useMockThreeD = builder.Environment.IsDevelopment() &&
                (builder.Configuration.GetValue<bool?>("ExternalApis:Tripo3D:UseMock") ?? true);
            if (useMockThreeD)
            {
                builder.Services.AddScoped<Services.Interfaces.IThreeDGenerationService, Services.Implementations.MockThreeDGenerationService>();
            }
            else
            {
                builder.Services.AddHttpClient<Services.Interfaces.IThreeDGenerationService, Services.Implementations.TripoThreeDGenerationService>((serviceProvider, httpClient) =>
                {
                    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                    var baseUrl = configuration["ExternalApis:Tripo3D:BaseUrl"] ?? "https://api.tripo3d.ai/v2/openapi/";
                    var apiKey = configuration["ExternalApis:Tripo3D:ApiKey"]?.Trim();
                    httpClient.BaseAddress = new Uri(baseUrl.EndsWith("/", StringComparison.Ordinal) ? baseUrl : $"{baseUrl}/");
                    httpClient.Timeout = TimeSpan.FromSeconds(configuration.GetValue<int?>("ExternalApis:Tripo3D:TimeoutSeconds") ?? 120);

                    if (!string.IsNullOrWhiteSpace(apiKey))
                        httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
                });
            }
            builder.Services.AddHttpClient<Services.Interfaces.ITryOnService, Services.Implementations.TryOnCloudTryOnService>((serviceProvider, httpClient) =>
            {
                var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                var baseUrl = configuration["ExternalApis:TryOnCloud:BaseUrl"] ?? "https://www.tryoncloud.com/api/";
                httpClient.BaseAddress = new Uri(baseUrl.EndsWith("/", StringComparison.Ordinal) ? baseUrl : $"{baseUrl}/");
                httpClient.Timeout = TimeSpan.FromSeconds(configuration.GetValue<int?>("ExternalApis:TryOnCloud:TimeoutSeconds") ?? 60);
            });

            var app = builder.Build();

            // ==========================================
            // 5. MIDDLEWARE PIPELINE
            // ==========================================
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            var staticFileContentTypes = new FileExtensionContentTypeProvider();
            staticFileContentTypes.Mappings[".glb"] = "model/gltf-binary";
            staticFileContentTypes.Mappings[".gltf"] = "model/gltf+json";
            app.UseStaticFiles(new StaticFileOptions
            {
                ContentTypeProvider = staticFileContentTypes
            });

            app.UseRouting();
            app.UseRateLimiter();

            app.Use(async (context, next) =>
            {
                var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                var stopwatch = Stopwatch.StartNew();

                try
                {
                    await next();
                }
                finally
                {
                    stopwatch.Stop();

                    var path = context.Request.Path.Value ?? string.Empty;
                    var shouldSkipLogging =
                        path.StartsWith("/css", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/js", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/lib", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/images", StringComparison.OrdinalIgnoreCase);

                    if (!shouldSkipLogging)
                    {
                        var statusCode = context.Response.StatusCode;
                        var elapsedMs = stopwatch.ElapsedMilliseconds;

                        if (statusCode >= StatusCodes.Status500InternalServerError)
                        {
                            logger.LogError("HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms",
                                context.Request.Method,
                                path,
                                statusCode,
                                elapsedMs);
                        }
                        else if (elapsedMs >= 1000)
                        {
                            logger.LogWarning("Slow HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms",
                                context.Request.Method,
                                path,
                                statusCode,
                                elapsedMs);
                        }
                        else
                        {
                            logger.LogInformation("HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms",
                                context.Request.Method,
                                path,
                                statusCode,
                                elapsedMs);
                        }
                    }
                }
            });

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapGet("/health", async (AppDbContext dbContext, ILogger<Program> logger) =>
            {
                try
                {
                    var databaseReachable = await dbContext.Database.CanConnectAsync();
                    if (!databaseReachable)
                    {
                        logger.LogWarning("Health check failed because the database is not reachable.");
                        return Results.Json(new
                        {
                            status = "Unhealthy",
                            database = "Unreachable",
                            checkedAt = DateTime.UtcNow
                        }, statusCode: StatusCodes.Status503ServiceUnavailable);
                    }

                    return Results.Ok(new
                    {
                        status = "Healthy",
                        database = "Reachable",
                        checkedAt = DateTime.UtcNow
                    });
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Health check failed with an exception.");
                    return Results.Json(new
                    {
                        status = "Unhealthy",
                        database = "Error",
                        checkedAt = DateTime.UtcNow
                    }, statusCode: StatusCodes.Status503ServiceUnavailable);
                }
            }).AllowAnonymous();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");
            
            app.MapRazorPages();

            // ==========================================
            // 6. OPTIONAL DATABASE MIGRATION & SEED DATA
            // ==========================================
            var applyMigrationsOnStartup = builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup");
            var seedOnStartup = builder.Configuration.GetValue<bool>("Database:SeedOnStartup");

            if (applyMigrationsOnStartup || seedOnStartup)
            {
                using var scope = app.Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                if (applyMigrationsOnStartup)
                {
                    dbContext.Database.Migrate();
                }

                if (seedOnStartup)
                {
                    DbInitializer.Seed(dbContext);
                }
            }

            app.Run();
        }
    }
}
