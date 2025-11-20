using BlazorCTH.Server.Services;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using server.DAL;
using server.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using System.Net;
using Microsoft.AspNetCore.Http;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
// Definir el nombre de la política CORS 
var MyAllowSpecificOrigins = "AllowAll";

builder.Services.AddDbContext<Contexto>(opt =>
{
    // La connection string debe estar en User Secrets o appsettings (ver instrucciones más abajo)
    opt.UseSqlServer(builder.Configuration.GetConnectionString("default"));
});

// Registrar el servicio de hash de contraseñas
builder.Services.AddScoped<IPasswordHashService, PasswordHashService>();
// Servicio de Email
builder.Services.AddScoped<IEmailService, EmailService>();

// Configurar CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyAllowSpecificOrigins,
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});

// --- AspNetCoreRateLimit configuration ---
// Necesita AddMemoryCache y registraciones específicas
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
// Opcional: si usas policies específicas
// builder.Services.Configure<IpRateLimitPolicies>(builder.Configuration.GetSection("IpRateLimitPolicies"));
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

// Si la app está detrás de proxy/reverse-proxy, habilitar Forwarded Headers para obtener la IP real
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Opcional: agregar known proxies o networks si es necesario
});

// JWT: leer sección "Jwt" desde configuración (User Secrets / appsettings)
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"];
var jwtIssuer = jwtSection["Issuer"];
var jwtAudience = jwtSection["Audience"];

// Validación de la clave JWT: fallar rápido si falta o es demasiado corta
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("Jwt:Key no está configurado. Define Jwt:Key en appsettings, User Secrets o variable de entorno.");
}

var keyBytes = Encoding.UTF8.GetBytes(jwtKey);
if (keyBytes.Length < 32) // Requerir al menos 256 bits para HS256
{
    throw new InvalidOperationException("Jwt:Key demasiado corta. Usa al menos 32 bytes (256 bits) de secreto.");
}

// Configurar autenticación JWT
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = true;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ValidateIssuer = !string.IsNullOrEmpty(jwtIssuer),
        ValidIssuer = jwtIssuer,
        ValidateAudience = !string.IsNullOrEmpty(jwtAudience),
        ValidAudience = jwtAudience,
        ValidateLifetime = true
    };
});

builder.Services.AddAuthorization();

// Rate limiting: política para el endpoint de login (por IP) - Sigue disponible como backup
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy<string>("LoginPolicy", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        // Token bucket: 5 intentos por minuto por IP (ajustable)
        return RateLimitPartition.GetTokenBucketLimiter(ip, _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = 5,
            TokensPerPeriod = 5,
            ReplenishmentPeriod = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.OnRejected = (context, ct) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return new ValueTask(context.HttpContext.Response.WriteAsync("Demasiadas peticiones. Inténtalo más tarde.", ct));
    };
});

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Aplicar forwarded headers antes del rate limiting para que AspNetCoreRateLimit vea la IP real
app.UseForwardedHeaders();

// Añadir AspNetCoreRateLimit middleware para aplicar reglas de IpRateLimiting (mover antes de UseRouting)
app.UseIpRateLimiting();

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseRouting();

app.UseCors(MyAllowSpecificOrigins);

// Rate limiter middleware (las acciones con [EnableRateLimiting] usarán la política)
app.UseRateLimiter();

// Autenticación y autorización
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();