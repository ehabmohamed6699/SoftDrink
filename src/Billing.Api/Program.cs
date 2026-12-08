using Billing.Api.Services;
using Billing.Api.Middleware;
using Billing.Application.Abstractions;
using Billing.Application.Abstractions.Repositories;
using Billing.Application.Result;
using Billing.Application.Subscriptions;
using Billing.Infrastructure.Persistence;
using Billing.Infrastructure.Repositories;
using Billing.Infrastructure.UnitOfWork;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSingleton<IResultBuilder, ResultBuilder>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, TenantContext>();

builder.Services.AddDbContext<BillingDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default") ?? "Server=(localdb)\\mssqllocaldb;Database=Billing;Trusted_Connection=True;"));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<IPlanRepository, PlanRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IPaymentEventRepository, PaymentEventRepository>();
builder.Services.AddScoped<ITenantRepository, TenantRepository>();
builder.Services.AddScoped<ICreateSubscriptionHandler, CreateSubscriptionHandler>();
builder.Services.AddScoped<IChangePlanHandler, ChangePlanHandler>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi("v1");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/{documentName}.yaml"); // serves /openapi/v1.yaml
}

app.UseMiddleware<LoggingMiddleware>();
app.UseExceptionHandler();
app.MapControllers();

app.Run();