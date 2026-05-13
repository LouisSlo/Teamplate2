using PJATK_APBD_Kol1_Gr17c_s34434.Repositories;
using PJATK_APBD_Kol1_Gr17c_s34434.Services;
// Usunęliśmy ten zepsuty "using", który wskazywał na Controllers

var builder = WebApplication.CreateBuilder(args);

// 1. TO JEST KLUCZOWE - Rejestracja kontrolerów (inaczej Swagger ich nie znajdzie!)
builder.Services.AddControllers(); 

// 2. Wstrzykiwanie zależności (nasz kucharz i kelner z poprzednich przykładów)
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(opt => opt.SwaggerEndpoint("/openapi/v1.json", "V1"));
}

app.UseHttpsRedirection();
app.UseAuthorization();

// 3. To uruchamia endpointy
app.MapControllers(); 

app.Run();