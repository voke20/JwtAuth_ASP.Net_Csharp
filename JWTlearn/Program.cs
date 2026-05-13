using JWTlearn.Data;
using Microsoft.EntityFrameworkCore;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        //header name the token goes to
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        //Http type - standard for Jwt
        Scheme = "Bearer",
        //scheme name must say bearer
        BearerFormat = "JWT",
        //tells swagger format is Jwt
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        //token goes to request header
        Description = "Paste your token here"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
// reads the entire JwtSettings section from appsettings.json

var secretKey = jwtSettings["SecretKey"]!;

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    // when a request comes in, use JWT to figure out who the user is

    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    // when authentication fails, return 401 behaviour
})
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            // true = verify the signature on every token

            IssuerSigningKey = new SymmetricSecurityKey(
                                    Encoding.UTF8.GetBytes(secretKey)),
            // key used to verify the signature and must be same to sign the token

            ValidateIssuer = true,
            ValidIssuer = jwtSettings["Issuer"],
            // check the token issues matches JwtAuthAPI

            ValidateAudience = true,
            ValidAudience = jwtSettings["Audience"],
            //check the token audience matched JwtAuthUsers

            ValidateLifetime = true,
            //this rejects expired token set to false

            ClockSkew = TimeSpan.Zero
            //default 5 extra mins of tolerance added by ASP.Net

        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
//must  run before authorization
app.UseAuthorization();

app.MapControllers();

app.Run();
