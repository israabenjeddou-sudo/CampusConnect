using CampusConnect.Data;
using CampusConnect.Middleware;
using CampusConnect.Models;
using CampusConnect.Models.Enums;
using CampusConnect.Services;
using CampusConnect.Services.Events;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

var resetAdminPassword = args.Contains("--reset-admin-password", StringComparer.OrdinalIgnoreCase);
var createDemoAccounts = args.Contains("--create-demo-accounts", StringComparer.OrdinalIgnoreCase);
var applicationArgs = args
    .Where(argument =>
        !string.Equals(argument, "--reset-admin-password", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(argument, "--create-demo-accounts", StringComparison.OrdinalIgnoreCase))
    .ToArray();
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = applicationArgs,
    ContentRootPath = ResolveContentRoot()
});

builder.Services.AddControllersWithViews();
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=campusconnect.db";
var sqliteConnection = new SqliteConnectionStringBuilder(connectionString);
if (sqliteConnection.DataSource != ":memory:" &&
    !sqliteConnection.DataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase) &&
    !Path.IsPathRooted(sqliteConnection.DataSource))
{
    sqliteConnection.DataSource = Path.GetFullPath(sqliteConnection.DataSource, builder.Environment.ContentRootPath);
}

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(sqliteConnection.ConnectionString));
builder.Services
    .AddIdentity<User, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "CampusConnect.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.SlidingExpiration = true;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<IUserNotificationService>(provider =>
    provider.GetRequiredService<NotificationService>());
builder.Services.AddScoped<IRoleNotificationService>(provider =>
    provider.GetRequiredService<NotificationService>());
builder.Services.AddScoped<INotificationService>(provider =>
    provider.GetRequiredService<NotificationService>());
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IPaymentProcessor, PaymentService>();
builder.Services.AddScoped<IPaymentService, PaymentServiceProxy>();
builder.Services.AddScoped<IPaymentMethodStrategy, CashPaymentStrategy>();
builder.Services.AddScoped<IPaymentMethodStrategy, CardPaymentStrategy>();
builder.Services.AddScoped<IPaymentMethodStrategy, BankTransferPaymentStrategy>();
builder.Services.AddScoped<IApplicationEventPublisher, ApplicationEventPublisher>();
builder.Services.AddScoped<NotificationEventObserver>();
builder.Services.AddScoped<IApplicationEventObserver<BookingCreatedEvent>>(provider =>
    provider.GetRequiredService<NotificationEventObserver>());
builder.Services.AddScoped<IApplicationEventObserver<BookingCancelledEvent>>(provider =>
    provider.GetRequiredService<NotificationEventObserver>());
builder.Services.AddScoped<IApplicationEventObserver<PaymentRecordedEvent>>(provider =>
    provider.GetRequiredService<NotificationEventObserver>());
builder.Services.AddScoped<IApplicationEventObserver<SubscriptionRequestedEvent>>(provider =>
    provider.GetRequiredService<NotificationEventObserver>());
builder.Services.AddScoped<DatabaseInitializer>();

var app = builder.Build();

if (createDemoAccounts && !app.Environment.IsDevelopment())
{
    throw new InvalidOperationException("La création des comptes de démonstration est réservée à l'environnement Development.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<ActiveUserMiddleware>();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    if (resetAdminPassword)
    {
        await db.Database.MigrateAsync();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Définissez BootstrapAdmin:Password avant la réinitialisation.");
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var administrators = await userManager.GetUsersInRoleAsync(Roles.Administrator);
        User? admin;
        if (administrators.Count == 1)
        {
            admin = administrators[0];
        }
        else if (administrators.Count == 0)
        {
            throw new InvalidOperationException("Aucun compte Administrateur n'existe dans cette base.");
        }
        else if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException(
                "Plusieurs comptes Administrateur existent. Définissez BootstrapAdmin:Email pour choisir lequel réinitialiser.");
        }
        else
        {
            admin = await userManager.FindByEmailAsync(email);
        }

        if (admin is null)
        {
            throw new InvalidOperationException("Le compte Administrateur configuré est introuvable.");
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Administrator))
        {
            throw new InvalidOperationException("Le compte indiqué n'a pas le rôle Administrateur.");
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(admin);
        var resetResult = await userManager.ResetPasswordAsync(admin, token, password);
        if (!resetResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Réinitialisation impossible : {string.Join("; ", resetResult.Errors.Select(error => error.Description))}");
        }

        var lockoutResult = await userManager.SetLockoutEndDateAsync(admin, null);
        if (!lockoutResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Impossible de retirer le verrouillage : {string.Join("; ", lockoutResult.Errors.Select(error => error.Description))}");
        }

        var failedCountResult = await userManager.ResetAccessFailedCountAsync(admin);
        if (!failedCountResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Impossible de réinitialiser le compteur d'échecs : {string.Join("; ", failedCountResult.Errors.Select(error => error.Description))}");
        }

        Console.WriteLine($"Mot de passe du compte Administrateur {admin.Email} réinitialisé. Vous pouvez relancer l'application.");
        return;
    }

    else
    {
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
        await initializer.InitializeAsync();
    }

    if (createDemoAccounts)
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        await CreateDemoAccountsAsync(dbContext, userManager);
        return;
    }
}

app.Run();

static string ResolveContentRoot()
{
    var applicationDirectory = AppContext.BaseDirectory;
    if (Directory.Exists(Path.Combine(applicationDirectory, "wwwroot")))
    {
        return applicationDirectory;
    }

    for (var directory = new DirectoryInfo(applicationDirectory); directory is not null; directory = directory.Parent)
    {
        if (File.Exists(Path.Combine(directory.FullName, "CampusConnect.csproj")))
        {
            return directory.FullName;
        }
    }

    return Directory.GetCurrentDirectory();
}

static async Task CreateDemoAccountsAsync(ApplicationDbContext db, UserManager<User> userManager)
{
    var demoUsers = new[]
    {
        (Email: "admin@campusconnect.test", FirstName: "Admin", LastName: "Démo", Role: Roles.Administrator),
        (Email: "coach@campusconnect.test", FirstName: "Coach", LastName: "Démo", Role: Roles.Coach),
        (Email: "membre@campusconnect.test", FirstName: "Membre", LastName: "Démo", Role: Roles.Member)
    };

    foreach (var demoUser in demoUsers)
    {
        if (await userManager.FindByEmailAsync(demoUser.Email) is not null)
        {
            throw new InvalidOperationException(
                $"Le compte de démonstration {demoUser.Email} existe déjà. Aucun mot de passe n'a été modifié.");
        }
    }

    var credentials = new List<(string Email, string Password)>();
    await using var transaction = await db.Database.BeginTransactionAsync();
    foreach (var demoUser in demoUsers)
    {
        var password = GenerateTemporaryPassword();
        var user = new User
        {
            FirstName = demoUser.FirstName,
            LastName = demoUser.LastName,
            Email = demoUser.Email,
            UserName = demoUser.Email,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Création de {demoUser.Email} impossible : {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, demoUser.Role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Affectation du rôle {demoUser.Role} impossible : {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }

        credentials.Add((demoUser.Email, password));
    }

    await transaction.CommitAsync();

    Console.WriteLine("Comptes de démonstration créés dans la base locale. Conservez ces mots de passe :");
    foreach (var credential in credentials)
    {
        Console.WriteLine($"{credential.Email} | {credential.Password}");
    }
}

static string GenerateTemporaryPassword()
{
    const string uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    const string lowercase = "abcdefghijkmnopqrstuvwxyz";
    const string digits = "23456789";
    const string symbols = "!@$%*-_";
    const string allCharacters = uppercase + lowercase + digits + symbols;
    var password = new char[20];

    password[0] = uppercase[RandomNumberGenerator.GetInt32(uppercase.Length)];
    password[1] = lowercase[RandomNumberGenerator.GetInt32(lowercase.Length)];
    password[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
    password[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];
    for (var index = 4; index < password.Length; index++)
    {
        password[index] = allCharacters[RandomNumberGenerator.GetInt32(allCharacters.Length)];
    }

    for (var index = password.Length - 1; index > 0; index--)
    {
        var swapIndex = RandomNumberGenerator.GetInt32(index + 1);
        (password[index], password[swapIndex]) = (password[swapIndex], password[index]);
    }

    return new string(password);
}

public partial class Program;
