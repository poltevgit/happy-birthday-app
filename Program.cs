using HB.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Подключение к PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Swagger UI (только в режиме разработки)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ===== ДЛЯ ДОСТУПА К ФОТОГРАФИЯМ =====
app.UseStaticFiles();  // Позволяет открывать фото по ссылке /uploads/...
// ====================================

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();