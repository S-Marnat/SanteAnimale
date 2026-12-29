var builder = WebApplication.CreateBuilder(args);


// Configuration des dépendances

builder.Services.AddControllers();
builder.Services.AddOpenApi();


// Construction de l'API
var app = builder.Build();


// Pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
