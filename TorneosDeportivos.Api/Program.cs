using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
app.Run();