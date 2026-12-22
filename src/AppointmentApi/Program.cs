using ClinicQueue.Api.Endpoints;
using ClinicQueue.Shared.Data;
using ClinicQueue.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddRabbitMq(builder.Configuration);
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            db.Database.EnsureCreated();
            SeedData.Seed(db);
            break;
        }
        catch (Exception ex) when (attempt < 20)
        {
            app.Logger.LogWarning("Database chưa sẵn sàng ({Attempt}/20): {Message}", attempt, ex.Message);
            Thread.Sleep(3000);
        }
    }
}

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapDoctorEndpoints();
app.MapAppointmentEndpoints();
app.MapQueueEndpoints();

app.Run();