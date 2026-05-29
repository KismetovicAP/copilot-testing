using GloboticketWeb.Services;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddRazorPages();

// Database - Legacy DbContext (used by both old and new code during migration)
builder.Services.AddDbContext<GloboticketDbContext>(options =>
    options.UseSqlite("Data Source=globoticket.db"));

builder.Services.AddSession();

// MediatR for CQRS (new architecture ready for future use)
builder.Services.AddMediatR(cfg => 
{
    cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
});

// Note: New DDD repositories are available but not yet used
// They will be activated once the database migration is complete
// For now, CQRS handlers use legacy services for backward compatibility

// Legacy services (currently used by both old Razor Pages and new CQRS commands)
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IBasketService, BasketService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPaymentProcessor, PaymentProcessor>();
builder.Services.AddScoped<IDiscountService, DiscountService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSession();
app.UseRouting();

app.UseAuthorization();

app.MapRazorPages();

app.Run();
