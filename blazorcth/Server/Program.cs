using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using server.DAL;
using server.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<Contexto>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("default"))
    ;

});
// Registrar el servicio de hash de contraseñas
builder.Services.AddScoped<IPasswordHashService, PasswordHashService>();

// Configurar CORS si es necesario
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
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


app.MapRazorPages();
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
