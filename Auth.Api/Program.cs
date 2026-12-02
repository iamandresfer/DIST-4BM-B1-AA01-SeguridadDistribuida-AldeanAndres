using System.Security.Claims;
using System.Text;
using Auth.Api.Data;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<AppUser, AppRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<AuthDbContext>()
.AddDefaultTokenProviders();

builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
    options.TokenLifespan = TimeSpan.FromMinutes(builder.Configuration.GetValue<int>("ResetToken:Minutes", 30)));

builder.Services.AddScoped<JwtTokenService>();

var jwtKey = Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? string.Empty);
var issuer = builder.Configuration["Jwt:Issuer"] ?? "AA01.Auth.Api";
var audience = builder.Configuration["Jwt:Audience"] ?? "AA01.Clientes";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = ClaimTypes.NameIdentifier,
        RoleClaimType = ClaimTypes.Role
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var id = context.Principal?.FindFirst("sub")?.Value
                     ?? context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var stamp = context.Principal?.FindFirst("stamp")?.Value;

            if (!Guid.TryParse(id, out var usuarioId) || string.IsNullOrEmpty(stamp))
            {
                context.Fail("Token sin identidad válida.");
                return;
            }

            var scopeFactory = context.HttpContext.RequestServices.GetRequiredService<IServiceScopeFactory>();
            using var scope = scopeFactory.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            var usuario = await userManager.FindByIdAsync(usuarioId.ToString());
            if (usuario is null || !usuario.Activo || JwtTokenService.HashStamp(usuario.SecurityStamp) != stamp)
            {
                context.Fail("La cuenta fue desactivada o las credenciales cambiaron.");
                return;
            }

            var identidad = (ClaimsIdentity)context.Principal!.Identity!;
            foreach (var claim in identidad.FindAll(ClaimTypes.Role).ToList())
                identidad.RemoveClaim(claim);

            foreach (var rol in await userManager.GetRolesAsync(usuario))
                identidad.AddClaim(new Claim(ClaimTypes.Role, rol));
        }
    };
})
.AddCookie("GoogleExternal", options =>
{
    options.Cookie.Name = "AA01.GoogleExternal";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
})
.AddGoogle(GoogleDefaults.AuthenticationScheme, options =>
{
    options.ClientId = builder.Configuration["Authentication:Google:ClientId"] ?? string.Empty;
    options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"] ?? string.Empty;
    options.SignInScheme = "GoogleExternal";
    options.CallbackPath = "/signin-google";
    options.Scope.Add("email");
    options.Scope.Add("profile");
    options.SaveTokens = true;
});

builder.Services.AddHttpClient<UsuariosClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:UsuariosUrl"] ?? "https://localhost:7152");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient<NotificacionesClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:NotificacionesUrl"] ?? "https://localhost:7153");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Auth.Api", Version = "v1" });

    var esquema = new OpenApiSecurityScheme
    {
        Description = "Escriba: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };

    c.AddSecurityDefinition("Bearer", esquema);
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = new List<string>()
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var servicios = scope.ServiceProvider;
    await SeedAsync(
        servicios.GetRequiredService<RoleManager<AppRole>>(),
        servicios.GetRequiredService<UserManager<AppUser>>(),
        app.Configuration);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static async Task SeedAsync(RoleManager<AppRole> roles, UserManager<AppUser> users, IConfiguration config)
{
    foreach (var nombre in new[] { "Cliente", "Administrador" })
    {
        if (!await roles.RoleExistsAsync(nombre))
            await roles.CreateAsync(new AppRole { Name = nombre });
    }

    var correo = config["SeedAdmin:Email"];
    var password = config["SeedAdmin:Password"];

    if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(password))
        return;

    var admin = await users.FindByEmailAsync(correo);

    if (admin is null)
    {
        admin = new AppUser
        {
            UserName = correo,
            Email = correo,
            Nombre = "Administrador",
            EmailConfirmed = true,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };

        var resultado = await users.CreateAsync(admin, password);
        if (!resultado.Succeeded)
            throw new InvalidOperationException(
                "No se pudo crear el administrador inicial: " +
                string.Join(", ", resultado.Errors.Select(e => e.Description)));
    }

    if (!await users.IsInRoleAsync(admin, "Administrador"))
        await users.AddToRoleAsync(admin, "Administrador");
}
