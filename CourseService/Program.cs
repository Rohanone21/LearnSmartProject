using CourseService.Data;
using CourseService.Repository;
using CourseService.Service;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ? DB
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("constr")));

// ? DI
builder.Services.AddScoped<CourseService.Repository.ICourseRepository, CourseService.Repository.CourseRepository>();
builder.Services.AddHttpClient<CourseService.Service.CourseService>();
builder.Services.AddScoped<IStudentAssessmentRepository,StudentAssessmentRepository>();
builder.Services.AddScoped<IEmailService,EmailService>();
builder.Services.AddScoped<ICourseService, CourseService.Service.CourseService>();

// ? CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ? AUTH (optional for now)
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = "https://localhost:5001";
        options.Audience = "course-api";

        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ? ORDER MATTERS
app.UseCors("AllowAll");

app.UseAuthentication();   // you missed this earlier ?
app.UseAuthorization();

app.MapControllers();

app.Run();