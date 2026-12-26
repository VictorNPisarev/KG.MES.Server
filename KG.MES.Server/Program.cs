using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using KG.MES.Server.Data;
using KG.MES.Server.Extensions;
using KG.MES.Server.Hubs;
using KG.MES.Shared.Serialization;
using KG.MES.Shared.Services;
using KG.MES.Server.Services.Interfaces;
using KG.MES.Shared.Models.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using KG.MES.Server.Services;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Регистрация DbContext
ConfigureDatabase(builder.Services, builder.Configuration);

// Инициализация часового пояса через конфиг
DateTimeExtensions.Initialize(builder.Configuration);

//Регистрация сервиса автоматической синхронизации enums и соответствующих таблиц в БД. Достаточно добавить новый элемент только в enum.
//работает для: NotificationEvent, 
builder.Services.AddHostedService<NotificationEventSeeder>();

// Регистрация API сервисов
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ISupplyService, ServerSupplyService>();
builder.Services.AddScoped<IWorkplaceService, WorkplaceService>();
builder.Services.AddScoped<OrderAttributeService>();
builder.Services.AddScoped<LeadTimeCalculationService>();
builder.Services.AddScoped<IUserDeviceService, UserDeviceService>();
builder.Services.AddScoped<ILicenseService, ServerLicenseService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthService, ServerAuthService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<INotificationAdminService, NotificationAdminService>();

// Glazing API client (внешний сервис проверки стеклопакетов)
var glazingApiBaseUrl = builder.Configuration["GlazingApi:BaseUrl"] ?? "http://localhost:5010";
var glazingApiTimeout = builder.Configuration.GetValue<int>("GlazingApi:TimeoutSeconds", 30);

builder.Services.AddHttpClient<IGlazingApiClient, GlazingApiClient>(client =>
{
	client.BaseAddress = new Uri(glazingApiBaseUrl);
	client.Timeout = TimeSpan.FromSeconds(glazingApiTimeout);
});


var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "super-secret-key-change-me-in-production";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "KG.MES.Server";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "KG.MES.Apps";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidIssuer = jwtIssuer,
			ValidateAudience = true,
			ValidAudience = jwtAudience,
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
			ValidateLifetime = true,
			ClockSkew = TimeSpan.Zero, // ← Важно: не даем запас по времени
			RoleClaimType = ClaimTypes.Role
		};
	});

builder.Services.AddAuthorization();

// Добавляем контроллеры с настройкой JSON (игнорировать циклы)
builder.Services.AddControllers()
	.AddJsonOptions(options =>
	{
		options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
		options.JsonSerializerOptions.WriteIndented = true;
		options.JsonSerializerOptions.Converters.Add(new TotalsDtoConverter());
	});

builder.Services.AddHttpClient();

// Добавляем SignalR
builder.Services.AddSignalR();

// Добавляем Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Настройка CORS для доступа с любых устройств
//builder.Services.AddCors(options =>
//{
//	options.AddPolicy("AllowAll", policy =>
//	{
//		policy.AllowAnyOrigin()   //Оставляю пока не реализована авторизация. Для SignalR с авторизацией нужно будет WithOrigins(...)
//			  .AllowAnyMethod()
//			  .AllowAnyHeader();
//			//  .AllowCredentials(); // ← ВАЖНО для SignalR! (но когда будет авторизация)
//	});
//});

builder.Services.AddCors(options =>
{
	//options.AddPolicy("AllowAll", policy =>
	//{
	//	// Читаем массив из конфига. Если его нет, берем пустой массив
	//	var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

	//	policy.WithOrigins(allowedOrigins)
	//		.AllowAnyMethod()
	//		.AllowAnyHeader()
	//		.AllowCredentials();
	//});
	// Политика для SignalR (браузерные клиенты)
	options.AddPolicy("SignalRPolicy", policy =>
	{
		var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

		policy.WithOrigins(allowedOrigins) // ← твой клиент Blazor
			.AllowAnyMethod()
			.AllowAnyHeader()
			.AllowCredentials(); // Обязательно для SignalR
	});

	// Политика для API (мобильные приложения)
	options.AddPolicy("ApiPolicy", policy =>
	{
		policy.AllowAnyOrigin()   // ← Мобильные приложения не имеют Origin
			.AllowAnyMethod()
			.AllowAnyHeader();
		// Без AllowCredentials!
	});

});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseCors();
//app.UseCors("AllowAll");

if (app.Environment.IsDevelopment())
{
	app.UseHttpsRedirection();
}

// Инициализация NotificationHelper (после app.Build())
var hubContext = app.Services.GetRequiredService<IHubContext<SignalRHub>>();
SignalRHelper.Initialize(hubContext);


app.MapControllers().RequireCors("ApiPolicy");

app.MapHub<SignalRHub>("/signalRHub").RequireCors("SignalRPolicy");

app.Run();

static void ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
{
	var connectionString = configuration.GetConnectionString("DefaultConnection")
	?? "Host=localhost;Port=5432;Database=KgMes;Username=postgres;Password=postgres";

	services.AddDbContext<AppDbContext>(options =>
		options.UseNpgsql(connectionString));
}

public partial class Program { }