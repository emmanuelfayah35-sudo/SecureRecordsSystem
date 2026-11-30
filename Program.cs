
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Models;
using SecureRecordsSystem.Services;


var builder = WebApplication.CreateBuilder(args);

// Connect to SQL Server
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Database connection string was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Configure ASP.NET Core Identity
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Password security
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;

        // Account security
        options.Lockout.MaxFailedAccessAttempts = 7;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.User.RequireUniqueEmail = true;

        // Require confirmed email before sign-in
        options.SignIn.RequireConfirmedEmail = true;

        options.Tokens.ProviderMap.Add(
    "EmailOtp",
    new TokenProviderDescriptor(typeof(EmailOtpTokenProvider)));
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

    builder.Services.AddScoped<
    IPasswordHasher<ApplicationUser>,
    PepperPasswordHasher>();

    builder.Services.AddTransient<EmailOtpTokenProvider>();

// Configure application cookies
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
});

builder.Services.AddMemoryCache();

// Add Razor Pages
builder.Services.AddRazorPages();

// Configure Gmail email settings
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

// Register the email sender service
builder.Services.AddTransient<IEmailSender, EmailSender>();

// Register the email confirmation service
builder.Services.AddTransient<EmailConfirmationService>();

// Register the audit trail service
builder.Services.AddScoped<AuditService>();
builder.Services.AddTransient<BackupService>();

var app = builder.Build();



// Automatically create system roles and the initial Administrator
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services
        .GetRequiredService<RoleManager<IdentityRole>>();

    var userManager = services
        .GetRequiredService<UserManager<ApplicationUser>>();

    // Create the five system roles first.
    await RoleSeeder.SeedRolesAsync(roleManager);

    // Create the initial Administrator if one does not exist.
    await AdministratorSeeder.CreateAdministratorAsync(
        userManager,
        roleManager,
        app.Configuration);
}



// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();


app.UseAuthentication();



// Enforce mandatory password changes after authentication.
app.Use(async (context, next) =>
{
    if (System.IO.Path.HasExtension(context.Request.Path.Value))
    {
        await next();
        return;
    }

    if (context.User.Identity?.IsAuthenticated == true)
    {
        var userManager = context.RequestServices
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.GetUserAsync(context.User);

        if (user != null)
        {
            var currentPath = context.Request.Path.Value ?? string.Empty;

            bool isChangePasswordPage = string.Equals(
                currentPath,
                "/Account/ChangePassword",
                StringComparison.OrdinalIgnoreCase);

            bool isLogoutPage = string.Equals(
                currentPath,
                "/Account/Logout",
                StringComparison.OrdinalIgnoreCase);

            if (user.MustChangePassword &&
                !isChangePasswordPage &&
                !isLogoutPage)
            {
                context.Response.Redirect("/Account/ChangePassword");
                return;
            }
        }
    }

    await next();
});


app.UseAuthorization();


app.MapStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
