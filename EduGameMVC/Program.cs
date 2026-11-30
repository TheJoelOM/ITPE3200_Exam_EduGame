using EduGameMVC.DAL;
using EduGameMVC.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
// Serilog writes logs to the console and to a new file in Logs/ each time the app starts.
builder.Services.AddSerilog((_, logger) => logger
    .MinimumLevel.Information()
    // Skip the very noisy SQL command logs from Entity Framework.
    .Filter.ByExcluding(logEvent =>
        logEvent.Properties.TryGetValue("SourceContext", out var sourceContext) &&
        sourceContext.ToString().Contains(
            "Microsoft.EntityFrameworkCore.Database.Command",
            StringComparison.Ordinal))
    .WriteTo.Console()
    .WriteTo.File($"Logs/edugame_{DateTime.Now:yyyyMMdd_HHmmss}.log"));

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity handles users, passwords, roles and the login cookie.
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/Login";
});


// Repositories (Data Access Layer). Scoped = one instance per HTTP request.
builder.Services.AddScoped<IQuestionRepository, QuestionRepository>();
builder.Services.AddScoped<ISubjectRepository, SubjectRepository>();
builder.Services.AddScoped<IAdventureRepository, AdventureRepository>();
builder.Services.AddScoped<IAdventureBestRecordRepository, AdventureBestRecordRepository>();

// Game services. The session stores the current battle between requests.
builder.Services.AddSingleton<IBattleRandom, SystemBattleRandom>();
builder.Services.AddScoped<BattleService>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

var app = builder.Build();

app.UseSerilogRequestLogging();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// The session must be enabled before the controllers that read the game from it.
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// On startup: apply database migrations and seed the admin role,
// the admin user (from user secrets) and the shared "Datasikkerhet" adventure.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        await db.Database.MigrateAsync();
    }
    catch (Exception exception)
    {
        var startupLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        startupLogger.LogCritical(exception, "Database migration failed during application startup.");
        throw;
    }

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    if (!await roleManager.RoleExistsAsync("Admin"))
        await roleManager.CreateAsync(new IdentityRole("Admin"));

    var adminEmail = app.Configuration["AdminBootstrap:Email"];
    var adminPassword = app.Configuration["AdminBootstrap:Password"];
    IdentityUser? admin = null;
    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new IdentityUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
        }
        if (!await userManager.IsInRoleAsync(admin, "Admin"))
            await userManager.AddToRoleAsync(admin, "Admin");
    }

    if (admin != null)
    {
        // Attach subjects migrated from the former ownerless question list to the initial administrator.
        var unownedPrivateSubjects = await db.Subjects.Where(s => !s.IsShared && s.OwnerId == null).ToListAsync();
        foreach (var subject in unownedPrivateSubjects) subject.OwnerId = admin.Id;
        if (unownedPrivateSubjects.Count > 0) await db.SaveChangesAsync();
    }

    var sharedSubject = await db.Subjects.FirstOrDefaultAsync(s => s.IsShared && s.Name == "Datasikkerhet");
    if (sharedSubject == null)
    {
        sharedSubject = new EduGameMVC.Models.Subject { Name = "Datasikkerhet", IsShared = true };
        db.Subjects.Add(sharedSubject);
        await db.SaveChangesAsync();
    }

    var standardAdventure = await db.Adventures.FirstOrDefaultAsync(a => a.IsShared && a.Name == "Datasikkerhet");
    if (standardAdventure == null)
    {
        standardAdventure = new EduGameMVC.Models.Adventure { Name = "Datasikkerhet", IsShared = true };
        db.Adventures.Add(standardAdventure);
        await db.SaveChangesAsync();
    }
    if (!await db.AdventureSubjects.AnyAsync(link => link.AdventureId == standardAdventure.Id && link.SubjectId == sharedSubject.Id))
    {
        db.AdventureSubjects.Add(new EduGameMVC.Models.AdventureSubject { AdventureId = standardAdventure.Id, SubjectId = sharedSubject.Id });
        await db.SaveChangesAsync();
    }
}


app.Run();
