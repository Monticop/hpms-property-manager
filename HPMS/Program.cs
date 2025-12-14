using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HPMS;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity.UI.Services;
using HPMS.Areas.Identity.Data;

var builder = WebApplication.CreateBuilder(args);

// Load connection string
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// Configure Database Context with retry policy
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        connectionString ?? "Server=(localdb)\\mssqllocaldb;Database=HPMSDB;Trusted_Connection=true;MultipleActiveResultSets=true;TrustServerCertificate=true;Connection Timeout=60;",
        sqlServerOptions => 
        {
            sqlServerOptions.CommandTimeout(180);
            sqlServerOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null
            );
            sqlServerOptions.MigrationsAssembly("HPMS");
        }
    ));

// Confirmation email service
builder.Services.AddTransient<IEmailSender, EmailSender>();

// Configure Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Add your services
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IWhatsAppService, WhatsAppService>();
builder.Services.AddScoped<IPropertyService, PropertyService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IOccupancyService, OccupancyService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<IReportService, ReportService>();

// Add Controllers with Views
builder.Services.AddControllersWithViews();

// Configure Google Authentication (values should come from configuration/env)
builder.Services.AddAuthentication()
    .AddGoogle(googleOptions =>
    {
        googleOptions.ClientId = builder.Configuration["Authentication:Google:ClientId"] ?? string.Empty;
        googleOptions.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"] ?? string.Empty;
        googleOptions.CallbackPath = "/signin-google";
    });

// Configure Authorization Policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("TenantOnly", policy => policy.RequireRole("Tenant"));
    options.AddPolicy("OfficerOnly", policy => policy.RequireRole("PropertyOfficer"));
    options.AddPolicy("SupervisorOnly", policy => policy.RequireRole("Supervisor"));
    options.AddPolicy("ManagerOnly", policy => policy.RequireRole("Manager"));
    options.AddPolicy("OwnerOnly", policy => policy.RequireRole("Owner"));
    options.AddPolicy("SuperAdminOnly", policy => policy.RequireRole("SuperAdmin"));
    options.AddPolicy("ReferrerOnly", policy => policy.RequireRole("Referrer"));
});

// Live updates
builder.Services.AddSignalR();

// Add Razor Pages
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Map Hub
app.MapHub<DashboardHub>("/dashboardHub");

// For MVC - point to Home controller
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// For Razor Pages
app.MapRazorPages();

// Database seeding with error handling
try
{
    await SeedRolesAsync(app);
    await SeedSuperAdminAsync(app);
    
    // Ensure database is created (optional - EF Core usually handles this)
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        // Only create if doesn't exist to avoid conflicts
        await db.Database.EnsureCreatedAsync();
    }
    
    Console.WriteLine("Database seeding completed successfully.");
}
catch (Exception ex)
{
    Console.WriteLine($"Database seeding failed: {ex.Message}");
    // Don't crash the app if seeding fails
    // The app should still run without seeded data
}

app.Run();

// -----------------------------
// Helper async methods for seeding
async Task SeedRolesAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    
    // Added all roles from your requirements
    string[] roles = { 
        "SuperAdmin", 
        "Manager", 
        "Supervisor", 
        "PropertyOfficer", 
        "Technician", 
        "Tenant",
        "Owner",
        "Referrer"
    };

    foreach (var role in roles)
    {
        try
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                Console.WriteLine($"Created role: {role}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to create role {role}: {ex.Message}");
            // Continue with other roles even if one fails
        }
    }
}

async Task SeedSuperAdminAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    
    // Check if super admin already exists
    var superAdminEmail = "admin@hpms.com";
    
    try
    {
        var existingUser = await userManager.FindByEmailAsync(superAdminEmail);
        
        if (existingUser == null)
        {
            var superAdmin = new ApplicationUser
            {
                UserName = superAdminEmail,
                Email = superAdminEmail,
                Name = "Super Admin",
                EmailConfirmed = true
            };
            
            var result = await userManager.CreateAsync(superAdmin, "Admin123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(superAdmin, "SuperAdmin");
                Console.WriteLine("Super Admin user created successfully");
            }
            else
            {
                Console.WriteLine("Failed to create Super Admin: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            Console.WriteLine("Super Admin user already exists");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Failed to seed super admin: {ex.Message}");
        // Don't crash the app if super admin seeding fails
    }
}