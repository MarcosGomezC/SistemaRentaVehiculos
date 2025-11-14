using BlazorCTH.Server.Services;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using server.DAL;
using server.Services;

var builder = WebApplication.CreateBuilder(args);
// Definir el nombre de la política CORS 
var MyAllowSpecificOrigins = "AllowAll";

builder.Services.AddDbContext<Contexto>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("default"));
});

// Registrar el servicio de hash de contraseñas
builder.Services.AddScoped<IPasswordHashService, PasswordHashService>();
// NUEVO: Servicio de Email
builder.Services.AddScoped<IEmailService, EmailService>();
// Configurar CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyAllowSpecificOrigins,
        builder =>
        {
            // Este método permite que tu Blazor Client (ejecutándose en cualquier puerto/dominio) 
            // pueda comunicarse con este Server API.
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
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
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseRouting();

app.UseCors(MyAllowSpecificOrigins);

app.MapRazorPages();
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();