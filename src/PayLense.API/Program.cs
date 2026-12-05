using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PayLense.API.Middleware;
using PayLense.Application.Common;
using PayLense.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o =>
    {
        
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var errors = ctx.ModelState
                .Where(x => x.Value!.Errors.Count > 0)
                .ToDictionary(
                    x => string.IsNullOrEmpty(x.Key) ? "general" : char.ToLowerInvariant(x.Key[0]) + x.Key[1..],
                    x => x.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

            return new BadRequestObjectResult(new { message = "Validation failed.", errors });
        };
    });

builder.Services.AddInfrastructure(builder.Configuration);

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
          ?? throw new InvalidOperationException("Jwt section is missing.");
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; 
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "PayLense API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the access token only."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();


var otpOpts = app.Configuration.GetSection("Otp").Get<OtpSettings>() ?? new OtpSettings();
if (!string.IsNullOrEmpty(otpOpts.FixedPhoneCode))
{
    if (otpOpts.FixedPhoneCode.Length != 6 || !otpOpts.FixedPhoneCode.All(char.IsDigit))
        throw new InvalidOperationException("Otp:FixedPhoneCode must be exactly 6 digits (or empty).");
    app.Logger.LogWarning("Phone OTP is using a FIXED code (Otp:FixedPhoneCode). Temporary - remove once an SMS provider is added.");
}
if (otpOpts.Sender.Equals("Smtp", StringComparison.OrdinalIgnoreCase))
{
    var mail = app.Configuration.GetSection("Email").Get<EmailSettings>() ?? new EmailSettings();
    if (string.IsNullOrWhiteSpace(mail.Host) || string.IsNullOrWhiteSpace(mail.FromEmail))
        throw new InvalidOperationException(
            "Otp:Sender is 'Smtp' but Email:Host / Email:FromEmail are not configured.");
}

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();  
app.UseAuthorization();
app.MapControllers();

app.Run();
