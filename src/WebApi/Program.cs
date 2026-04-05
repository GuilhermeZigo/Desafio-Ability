using WebApi.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Exchange Rate API",
        Version = "v1",
        Description = "Exposes currency exchange rates collected by the RPA Worker."
    });
    c.IncludeXmlComments(
        Path.Combine(AppContext.BaseDirectory, "WebApi.xml"),
        includeControllerXmlComments: true);
});

builder.Services.AddSingleton<IExchangeRateReadRepository, SqliteExchangeRateReadRepository>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Exchange Rate API v1");
    c.RoutePrefix = string.Empty; // Swagger na raiz
});

app.MapControllers();

app.Run();
