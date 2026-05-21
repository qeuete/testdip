using APISportFoodStore;
using APISportFoodStore.Logging;
using APISportFoodStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System;
using AppLogger = APISportFoodStore.Logging.ILogger;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
      .AllowAnyHeader()
      .AllowAnyMethod();

    });
});

builder.Services.AddDbContext<FoodStoreDbContext>(x =>
x.UseSqlServer(builder.Configuration.GetConnectionString("con")));
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("Email"));
builder.Services.AddSingleton(resolver =>
    resolver.GetRequiredService<IOptions<EmailSettings>>().Value);
builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddSingleton<AppLogger, Logger>();
var app = builder.Build()
    ;
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FoodStoreDbContext>();

    db.Database.Migrate();

    if (!db.Roles.Any())
    {
        db.Roles.AddRange(
            new Role { Name = "User" },
            new Role { Name = "Admin" },
            new Role { Name = "Manager" },
            new Role { Name = "Delivery" }
        );

        db.SaveChanges();
    }
    if (!db.DeliveryTimeSlots.Any())
    {
        db.DeliveryTimeSlots.AddRange(
            new DeliveryTimeSlot { TimeRange = "10:00-18:00" },
            new DeliveryTimeSlot { TimeRange = "18:00-22:00" }
        );

        db.SaveChanges();
    }
    if (!db.OrderStatuses.Any())
    {
        db.OrderStatuses.AddRange(
            new OrderStatus { Name = "Оформлен" },
            new OrderStatus { Name = "В работе" },
            new OrderStatus { Name = "В пути" },
            new OrderStatus { Name = "Доставлен" },
            new OrderStatus { Name = "Завершен" },
            new OrderStatus { Name = "Отменен" }
        );

        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

app.UseCors();

app.UseAuthorization();

app.MapControllers();

app.Run();
