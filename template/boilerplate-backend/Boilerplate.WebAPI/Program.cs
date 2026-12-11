using System;
using System.Collections.Generic;
using System.Net;
using Altcha.AspNetCore;
using Boilerplate.Business;
using Boilerplate.Middleware;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Extensions;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Initializers;
using Boilerplate.WebAPI.Extensions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Reflection;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Business.Hubs;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Web;
using Boilerplate.WebAPI.Filters;
using Boilerplate.WebAPI.Handlers;
using Boilerplate.WebAPI.HealthChecks;
using Boilerplate.WebAPI.Middlewares;
using Boilerplate.WebAPI.Problems;
using Boilerplate.WebAPI.Stores;
using StackExchange.Redis;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi;

namespace Boilerplate.WebAPI
{
    public class Program
    {
        private const string ClientCorsPolicy = "ClientCorsPolicy";
        private const string BotCheckSecretMessage = "The 'Altcha:HmacSignatureSecret' and 'Altcha:HmacKeySignatureSecret' settings must be at least 32 bytes long.";

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.AddTelemetry();

            // Add services to the container.
            builder.Services.AddOptions<AuthorizationOptions>()
                .Bind(builder.Configuration.GetSection(AuthorizationOptions.Authorization))
                .Validate(x => AccessTokenValidationHelper.IsValidKey(x.Jwt?.Key), AccessTokenValidationHelper.InvalidKeyMessage)
                .Validate(x => AccountTokenHelper.IsValidKey(x.EmailToken?.Key), AccountTokenHelper.InvalidKeyMessage)
                .Validate(x => TwoFactorSecretHelper.IsValidKey(x.TwoFactor?.Key), TwoFactorSecretHelper.InvalidKeyMessage)
                .ValidateOnStart();
            builder.Services.AddAltcha(builder.Configuration.GetSection(AltchaDefaults.ConfigurationSection));
            builder.Services.Replace(ServiceDescriptor.Singleton<IAltchaReplayStore, AltchaReplayStore>());
            builder.Services.AddOptions<AltchaOptions>()
                .Validate(x => AccountTokenHelper.IsValidKey(x.HmacSignatureSecret) && AccountTokenHelper.IsValidKey(x.HmacKeySignatureSecret), BotCheckSecretMessage)
                .ValidateOnStart();
            builder.Services.Configure<AdministrationOptions>(builder.Configuration.GetSection(AdministrationOptions.Administration));
            builder.Services.Configure<ClientOptions>(builder.Configuration.GetSection(ClientOptions.Client));
            builder.Services.Configure<FileStorageOptions>(builder.Configuration.GetSection(FileStorageOptions.FileStorage));
#if EXTERNAL_LOGIN
            builder.Services.Configure<ExternalLoginOptions>(builder.Configuration.GetSection(ExternalLoginOptions.ExternalLogin));
#endif
            builder.Services.Configure<RateLimitingOptions>(builder.Configuration.GetSection(RateLimitingOptions.RateLimiting));
            builder.Services.AddSingleton(TimeProvider.System);

            builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = AppProblemDetails.AddTraceId);
            builder.Services.AddControllers(options =>
            {
                options.Filters.Add<MaintenanceModeFilter>();
                options.Filters.Add<ModelValidationFilter>();
            });

            var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
            builder.Services.AddCors(options =>
            {
                options.AddPolicy(ClientCorsPolicy, policy =>
                    policy.WithOrigins(corsOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials()
                        .WithExposedHeaders(HeaderNames.ContentDisposition));
            });

            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "Boilerplate API", Version = "v1" });
                options.SchemaFilter<EnumNameSchemaFilter>();
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    In = ParameterLocation.Header,
                    Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "bearer"
                });
                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecuritySchemeReference("Bearer", document),
                        new List<string>()
                    }
                });
            });

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultSignInScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultSignOutScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(o =>
            {
                o.TokenValidationParameters = AccessTokenValidationHelper.CreateParameters(builder.Configuration.GetAuthorizationOptions().Jwt);
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var sessionId = context.Principal.GetSessionId();
                        if (sessionId == null)
                        {
                            return;
                        }

                        try
                        {
                            var isRevoked = await context.HttpContext.RequestServices.GetRequiredService<ISessionRevocationManager>().IsRevokedAsync(sessionId.Value, context.HttpContext.RequestAborted);
                            if (isRevoked)
                            {
                                context.Fail(Errors.SessionExpired);
                            }
                        }
                        catch (OperationCanceledException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
                        {
                            context.NoResult();
                        }
                    },
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query[Realtime.AccessTokenQueryParameter].ToString();
                        if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments(Realtime.HubPath))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
#if EXTERNAL_LOGIN
            }).AddExternalLogins(builder.Configuration.GetSection(ExternalLoginOptions.ExternalLogin).Get<ExternalLoginOptions>() ?? new ExternalLoginOptions());
#else
            });
#endif

            builder.Services.AddDatabase(builder.Configuration.GetConnectionString("DatabaseConnection"));

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
                {
                    options.KnownProxies.Add(IPAddress.Parse(proxy));
                }

                foreach (var network in builder.Configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
                {
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
                }
            });

            builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var redisOptions = ConfigurationOptions.Parse(builder.Configuration.GetConnectionString("CacheConnection") ?? string.Empty);
                redisOptions.AbortOnConnectFail = false;
                redisOptions.ChannelPrefix = RedisChannel.Literal(Realtime.RedisChannelPrefix);
                return ConnectionMultiplexer.Connect(redisOptions);
            });

            builder.Services.AddSharedDataProtection(builder.Configuration.GetSection(DataProtectionKeyOptions.DataProtection).Get<DataProtectionKeyOptions>()?.Certificate, builder.Environment);

            builder.Services.AddHsts(options =>
            {
                options.MaxAge = TimeSpan.FromDays(365);
                options.IncludeSubDomains = true;
            });

            builder.Services.AddHealthChecks()
                .AddDbContextCheck<DatabaseContext>(Health.Database, tags: [Health.ReadyTag])
                .AddCheck<RedisHealthCheck>(Health.Redis, tags: [Health.ReadyTag]);

            builder.Services.AddStackExchangeRedisCache(_ => { });
            builder.Services.AddOptions<RedisCacheOptions>().Configure<IConnectionMultiplexer>((options, connectionMultiplexer) => options.ConnectionMultiplexerFactory = () => Task.FromResult(connectionMultiplexer));

            builder.Services.AddSignalR().AddStackExchangeRedis();
            builder.Services.AddSingleton<IUserIdProvider, UserIdProvider>();
            builder.Services.AddOptions<RedisOptions>().Configure<IConnectionMultiplexer>((options, connectionMultiplexer) => options.ConnectionFactory = _ => Task.FromResult(connectionMultiplexer));

            builder.Services.AddScoped(options =>
            {
                var httpContextAccessor = options.GetRequiredService<IHttpContextAccessor>();
                return new AppSession
                {
                    UserId = httpContextAccessor?.HttpContext?.User.GetUserId(),
                    UserEmail = httpContextAccessor?.HttpContext?.User.GetUserEmail(),
                    UserName = httpContextAccessor?.HttpContext?.User.GetUserName(),
#if IMPERSONATION
                    SessionId = httpContextAccessor?.HttpContext?.User.GetSessionId(),
                    ImpersonatorId = httpContextAccessor?.HttpContext?.User.GetImpersonatorId()
#else
                    SessionId = httpContextAccessor?.HttpContext?.User.GetSessionId()
#endif
                };
            });

            //Register services dynamically
            builder.Services.RegisterServicesWithAttributes(Assembly.GetAssembly(typeof(MiddlewareAssemblyReference)));
            builder.Services.RegisterServicesWithAttributes(Assembly.GetAssembly(typeof(StorageAssemblyReference)));
            builder.Services.RegisterServicesWithAttributes(Assembly.GetAssembly(typeof(BusinessAssemblyReference)));
            builder.Services.RegisterServicesWithAttributes(Assembly.GetAssembly(typeof(WebAssemblyReference)));

            var app = builder.Build();

            app.UseForwardedHeaders();
            app.UseMiddleware<SecurityHeadersMiddleware>();
            app.UseExceptionHandler();
            app.UseStatusCodePages();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            else
            {
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseCors(ClientCorsPolicy);

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(name: "AreaRoute", pattern: "{area:exists}/{controller=Account}/{action=Login}/{id?}");
            app.MapHealthChecks(Health.LivePath, new HealthCheckOptions { Predicate = _ => false });
            app.MapHealthChecks(Health.ReadyPath, new HealthCheckOptions { Predicate = check => check.Tags.Contains(Health.ReadyTag) });
            app.MapHub<NotificationHub>(Realtime.HubPath, options => options.CloseOnAuthenticationExpiration = true);

            // Migrate and seed the database
            DatabaseInitializer.InitializeDatabase(app.Services, app.Environment);

            app.Run();
        }
    }
}