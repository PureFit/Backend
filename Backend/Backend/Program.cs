using Backend.Application.Common;
using Backend.Infrastructure;
using Backend.Application.Repositories;
using Backend.Application.Services;
using Backend.Application.Services.impl;
using Backend.Middleware;
using Backend.Hubs;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Repositories;
using Backend.Infrastructure.Services;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Serilog;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .Filter.ByExcluding(e => e.Properties.TryGetValue("RequestPath", out var rp) && rp.ToString().Contains("hangfire"))
    .WriteTo.Console()
    .WriteTo.File("logs/purefit_log-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7)
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddOpenApi();

var dataSourceBuilder = new NpgsqlDataSourceBuilder(builder.Configuration.GetConnectionString("DefaultConnection"));
dataSourceBuilder.EnableDynamicJson();
dataSourceBuilder.UseVector();
var dataSource = dataSourceBuilder.Build();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(dataSource, o => o.UseVector())
           .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.Configure<CloudinarySettings>(builder.Configuration.GetSection("CloudinarySettings"));
builder.Services.Configure<GoogleSettings>(builder.Configuration.GetSection("GoogleSettings"));
builder.Services.Configure<SvgSettings>(builder.Configuration.GetSection("SvgSettings"));
builder.Services.Configure<RedisConfig>(builder.Configuration.GetSection("RedisConfig"));
builder.Services.Configure<MuscleCalculatorConfig>(builder.Configuration.GetSection("MuscleCalculatorConfig"));
builder.Services.Configure<ExerciseParameterConfig>(builder.Configuration.GetSection("ExerciseParameterConfig"));

builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, SidUserIdProvider>();

var redisConnectionString = builder.Configuration["RedisConfig:ConnectionString"]!;
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnectionString;
    options.InstanceName = builder.Configuration["RedisConfig:KeyPrefix"];
});
builder.Services.AddSingleton<ICacheService, RedisCacheService>();

var jwtSection = builder.Configuration.GetSection("JwtSettings");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSection["SecretKey"]!))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/achievements"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddHttpClient();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IImageOrchestratorService, ImageOrchestratorService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IUserInfoRepository, UserInfoRepository>();
builder.Services.AddScoped<IUserMetricLogRepository, UserMetricLogRepository>();
builder.Services.AddScoped<IImageRetrieverService, CloudinaryService>();
builder.Services.AddScoped<IUserGoogleTokenRepository, UserGoogleTokenRepository>();
builder.Services.AddScoped<IGoogleOAuthService, GoogleOAuthService>();
builder.Services.AddHttpClient<GoogleOAuthService>();

builder.Services.AddScoped<IExerciseService, ExerciseService>();
builder.Services.AddScoped<IExerciseRepository, ExerciseRepository>();
builder.Services.AddScoped<IExerciseAiEvaluator, ExerciseAiEvaluatorService>();

builder.Services.AddScoped<ISvgManipulationService, SvgManipulationService>();
builder.Services.AddScoped<IMuscleVisualizationService, MuscleVisualizationService>();

builder.Services.AddScoped<ITrainingSetRepository, TrainingSetRepository>();
builder.Services.AddScoped<ISetLikeRepository, SetLikeRepository>();
builder.Services.AddScoped<ITrainingSetService, TrainingSetService>();
builder.Services.AddScoped<IMuscleCalculatorService, MuscleCalculatorService>();
builder.Services.AddScoped<IWorkoutLoadService, WorkoutLoadService>();
builder.Services.AddScoped<ITrainingSessionRepository, TrainingSessionRepository>();
builder.Services.AddScoped<ITrainingSessionService, TrainingSessionService>();
builder.Services.AddScoped<IRecoveryService, RecoveryService>();
builder.Services.AddScoped<IExerciseRecordRepository, ExerciseRecordRepository>();
builder.Services.AddScoped<IExerciseRecordService, ExerciseRecordService>();

builder.Services.Configure<GroqSettings>(builder.Configuration.GetSection("GroqSettings"));
builder.Services.Configure<ClaudeSettings>(builder.Configuration.GetSection("ClaudeSettings"));
builder.Services.Configure<GeminiSettings>(builder.Configuration.GetSection("GeminiSettings"));
builder.Services.Configure<AiSettings>(builder.Configuration.GetSection("AiSettings"));
builder.Services.AddScoped<IAiProvider, AiProvider>();
builder.Services.AddHttpClient<GroqClient>();
builder.Services.AddHttpClient<ClaudeClient>();
builder.Services.AddHttpClient<GeminiClient>(c => c.Timeout = TimeSpan.FromMinutes(5));
builder.Services.AddSingleton<GroqLogger>();
builder.Services.AddSingleton<ClaudeLogger>();
builder.Services.AddSingleton<GeminiLogger>();
builder.Services.AddKeyedTransient<IAIClient>("chat", (sp, _) => sp.GetRequiredService<GroqClient>());
builder.Services.AddKeyedTransient<IAIClient>("plan", (sp, _) => sp.GetRequiredService<GeminiClient>());

builder.Services.AddHttpClient<GeminiEmbeddingClient>();
builder.Services.AddScoped<IEmbeddingClient, GeminiEmbeddingClient>();
builder.Services.AddScoped<IExerciseEmbeddingService, ExerciseEmbeddingService>();
builder.Services.AddScoped<IExerciseTranslationService, ExerciseTranslationService>();
builder.Services.AddScoped<IMetadataTranslationService, MetadataTranslationService>();

builder.Services.AddScoped<IAIService, AIService>();
builder.Services.AddScoped<IPromptBuilder, PromptBuilder>();
builder.Services.AddScoped<ICorePromptEnricher, CorePromptEnricher>();
builder.Services.AddScoped<IPlanSkeletonGenerator, PlanSkeletonGenerator>();
builder.Services.AddScoped<IExerciseSlotResolver, ExerciseSlotResolver>();
builder.Services.AddScoped<IPlanGenerator, PlanGenerator>();
builder.Services.AddScoped<IPlanRepository, PlanRepository>();
builder.Services.AddScoped<IPlanScheduler, PlanScheduler>();
builder.Services.AddScoped<IPlanService, PlanService>();

builder.Services.Configure<UsageLimitsConfig>(builder.Configuration.GetSection("UsageLimits"));
builder.Services.AddScoped<IAIChatService, AIChatService>();
builder.Services.AddScoped<IUsageLimiterService, UsageLimiterService>();
builder.Services.AddScoped<IChatPromptBuilder, ChatPromptBuilder>();
builder.Services.AddScoped<IChatHistoryCache, ChatHistoryCache>();
builder.Services.AddScoped<IChatToolProvider, ChatToolProvider>();
builder.Services.AddScoped<IChatToolExecutor, ChatToolExecutor>();
builder.Services.AddScoped<IChatAgentLoop, ChatAgentLoop>();

builder.Services.AddScoped<IAchievementRepository, AchievementRepository>();
builder.Services.AddScoped<IAchievementService, AchievementService>();

builder.Services.AddScoped<IFriendshipRepository, FriendshipRepository>();
builder.Services.AddScoped<ISocialService, SocialService>();

builder.Services.AddScoped<IAchievementNotifier, SignalRAchievementNotifier>();

builder.Services.Configure<StripeSettings>(builder.Configuration.GetSection("StripeSettings"));
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();

var connStr = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddHangfire(c => c
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(o => o.UseNpgsqlConnection(connStr)));
builder.Services.AddHangfireServer(o => o.WorkerCount = 2);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var pending = db.Database.GetPendingMigrations().ToList();
        logger.LogInformation("Pending migrations ({Count}): {Migrations}", pending.Count, string.Join(", ", pending));
        db.Database.Migrate();
        logger.LogInformation("Migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Migration failed.");
        throw;
    }
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();


app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SubscriptionCheckMiddleware>();
app.MapControllers();
app.MapHub<AchievementHub>("/hubs/achievements");
var adminKey = app.Configuration["AdminSettings:SecretKey"] ?? "";
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = [new HangfireAdminKeyFilter(adminKey)]
});

app.Run();
