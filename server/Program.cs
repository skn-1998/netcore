using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Infrastructure;
using Server.Repositories;
using Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// S3
builder.Services.Configure<S3Options>(builder.Configuration.GetSection(S3Options.SectionName));
builder.Services.AddSingleton<IStorageService, S3StorageService>();

// 日記 CRUD
builder.Services.AddScoped<IDiaryRepository, EfDiaryRepository>();
builder.Services.AddScoped<IDiaryService,    DiaryService>();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // [ApiController] の自動バリデーションエラーを VALIDATION_ERROR 形式に統一
        options.InvalidModelStateResponseFactory = context =>
        {
            var details = context.ModelState
                .Where(kv => kv.Value?.Errors.Count > 0)
                .ToDictionary(
                    kv => kv.Key.TrimStart('$').TrimStart('.'),
                    kv => kv.Value!.Errors.Select(e => e.ErrorMessage).ToArray()
                );

            var body = new
            {
                message = "入力に誤りがあります。",
                code    = "VALIDATION_ERROR",
                details
            };

            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(body);
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();

public partial class Program { }
