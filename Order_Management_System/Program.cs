using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Order_Management_System.Assist.Classes_service;
using Order_Management_System.Assist.interfaces_service;
using Order_Management_System.Context;
using Order_Management_System.Entity;
using Order_Management_System.Exceptions;
using Order_Management_System.Infrastructure;
using Order_Management_System.Notifications;
using Order_Management_System.Payments;
using Order_Management_System.Repo.Repo_classes;
using Order_Management_System.Repo.Repo_Interfaces;
using Order_Management_System.Security;
using Order_Management_System.Service.ClassService;
using Order_Management_System.Service.IService;
using Order_Management_System.Services.Service_classes;
using Order_Management_System.Services.Service_Interfaces;

namespace Order_Management_System
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            // one error format (RFC 7807 problem details) for validation, business and unexpected errors
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // Database engine is chosen through IDatabaseProvider (SQL Server here, SQLite in the tests).
            builder.Services.AddSingleton<IDatabaseProvider, SqlServerDatabaseProvider>();
            builder.Services.AddDbContext<context>((serviceProvider, options) =>
            {
                var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                serviceProvider.GetRequiredService<IDatabaseProvider>()
                    .Configure(options, configuration.GetConnectionString("DefaultConnection"));
            });

            builder.Services.AddIdentity<Application_user, IdentityRole>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                })
                .AddEntityFrameworkStores<context>()
                .AddDefaultTokenProviders();

            builder.Services.AddAuthentication(option =>
            {
                option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                option.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                option.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer();

            // Token validation is configured lazily so the key is read from the final configuration
            // (user-secrets / environment variables) and never has to live in appsettings.json.
            builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IConfiguration>((options, configuration) =>
                {
                    var jwt = JwtSettings.From(configuration);
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwt.Issuer,
                        ValidAudience = jwt.Audience,
                        IssuerSigningKey = jwt.CreateSigningKey(),
                        ClockSkew = TimeSpan.Zero
                    };
                });

            builder.Services.AddAuthorization();

            builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
            builder.Services.AddScoped<IEmailService, SmtpEmailService>();

            builder.Services.AddSingleton<IPaymentStrategy, CashOnDeliveryPayment>();
            builder.Services.AddSingleton<IPaymentStrategy, CreditCardPayment>();
            builder.Services.AddSingleton<IPaymentStrategy, WalletPayment>();
            builder.Services.AddScoped<IPaymentService, PaymentService>();

            builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
            builder.Services.AddScoped<ICustomerService, CustomerService>();
            builder.Services.AddScoped<Iorderrepo, OrderRepo>();
            builder.Services.AddScoped<IOrderService, OrderService>();
            builder.Services.AddScoped<IProductService, ProductService>();
            builder.Services.AddScoped<IproductRepo, ProductRepo>();
            builder.Services.AddScoped<iserviceInvoice, InvoicesService>();
            builder.Services.AddScoped<IInvoiceRepo, InvoiceRepo>();
            builder.Services.AddScoped<IJwtService, JwtService>();

            builder.Services.AddHostedService<DatabaseInitializer>();

            var app = builder.Build();

            app.UseExceptionHandler();
            app.UseStatusCodePages();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            await app.RunAsync();
        }
    }
}
