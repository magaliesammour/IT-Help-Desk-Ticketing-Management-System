using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces.Email;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Application.Services;
using ItHelpDesk.Application.Services.Tickets;
using ItHelpDesk.Infrastructure.Data;
using ItHelpDesk.Infrastructure.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<IAuthService, AuthService>(); // Register the AuthService for dependency injection
builder.Services.AddScoped<IEmailService, EmailService>();//Sending Emails 
builder.Services.AddScoped<ITicketService, TicketService>();//ticket service 
builder.Services.AddScoped<ICategoryService, CategoryService>();//category servicee 
builder.Services.AddScoped<IPriorityService, PriorityService>();//priority servcie 
builder.Services.AddScoped<IUserService, UserService>(); //user service
builder.Services.AddScoped<IAuditLogService, AuditLogService>();//Audits
builder.Services.AddScoped<IAssetService, AssetService>(); //assets
builder.Services.AddHostedService<EmailToTicketService>();//Emailtoticket service

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


//Register the database connection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString))
);


//Register JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});


//Register Controllers + Swagger
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();
app.UseCors("AllowReactApp");


//Configure the request pipeline 
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseHttpsRedirection();


// Important Note: Authentication must come before Authorization 
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();