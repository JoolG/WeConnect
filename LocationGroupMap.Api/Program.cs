using LocationGroupMap.Api.Data;
using LocationGroupMap.Api.Hubs;
using LocationGroupMap.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazor", policyBuilder =>
    {
        policyBuilder.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Server=localhost;Database=LocationGroupMap;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False";
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// SignalR
builder.Services.AddSignalR();

// Application services
builder.Services.AddScoped<GroupService>();
builder.Services.AddScoped<LocationService>();
builder.Services.AddScoped<JoinCodeGenerator>();

builder.Services.AddOpenApi();
builder.Services.AddControllers();

var app = builder.Build();

// Migrate database on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AllowBlazor");
app.MapControllers();
app.MapHub<LocationHub>("/hubs/location");

app.Run();

// Run the following commands in the terminal:
// dotnet tool install --global dotnet-ef
// dotnet ef migrations add InitialSqlServer --project .\LocationGroupMap.Api --startup-project .\LocationGroupMap.Api
// dotnet ef database update --project .\LocationGroupMap.Api --startup-project .\LocationGroupMap.Api
