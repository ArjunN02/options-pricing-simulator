using FluentValidation;
using Npgsql;
using System.Text.Json.Serialization;
using PricingModel.Application.FluentValidation;
using PricingModel.Application.Quotes;
using PricingModel.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
var confidentialConfiguration = new ConfigurationBuilder()
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("confidential.json", optional: false, reloadOnChange: false)
    .Build();
builder.Configuration.AddConfiguration(confidentialConfiguration);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddValidatorsFromAssemblyContaining<QuoteRequestValidator>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var connectionString = confidentialConfiguration.GetConnectionString("PricingModel")
    ?? throw new InvalidOperationException(
        "Missing ConnectionStrings:PricingModel. Add it to the local confidential.json file.");
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddScoped<QuoteService>();
builder.Services.AddScoped<IQuoteRepository, QuoteRepository>();

var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseCors("Frontend");
app.MapControllers();
app.Run();
