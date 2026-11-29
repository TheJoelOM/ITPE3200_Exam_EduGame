using EduGameAPI.Data;

using EduGameAPI.Models;

using EduGameAPI.Repositories;

using EduGameAPI.Services;

using Microsoft.EntityFrameworkCore;

using Microsoft.AspNetCore.Identity;
 

var builder = WebApplication.CreateBuilder(args);

 

builder.Services.AddControllers();
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi();

 

builder.Services.AddDbContext<ApplicationDbContext>(options =>

    options.UseSqlite(

        builder.Configuration.GetConnectionString("DefaultConnection")));

 
builder.Services.AddIdentityApiEndpoints<IdentityUser>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddAuthorization();
builder.Services.AddScoped<IQuestionRepository, QuestionRepository>();
builder.Services.AddScoped<StudyRepository>();

builder.Services.AddScoped<BattleService>();

 

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>

{

    options.IdleTimeout = TimeSpan.FromMinutes(45);

    options.Cookie.IsEssential = true;

    options.Cookie.HttpOnly = true;

    options.Cookie.SameSite = SameSiteMode.Lax;

});

 

builder.Services.AddCors(options =>

    options.AddPolicy("React", policy => policy

        .WithOrigins("http://localhost:5173")

        .AllowAnyHeader()

        .AllowAnyMethod()

        .AllowCredentials()));

 

var app = builder.Build();

 

if (app.Environment.IsDevelopment())

    app.MapOpenApi();

else

    app.UseHttpsRedirection();

 

app.UseRouting();
app.UseExceptionHandler();

app.UseCors("React");

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api/auth").MapIdentityApi<IdentityUser>();
app.MapControllers();

// Add shared starter questions if the database has none.

using (var scope = app.Services.CreateScope())

{

    var db = scope.ServiceProvider

        .GetRequiredService<ApplicationDbContext>();

    await db.Database.MigrateAsync();

 

    if (!await db.Questions.AnyAsync(q =>

            q.Subject == "Datasikkerhet" && q.OwnerId == null))

    {

        db.Questions.AddRange(

            new Question {

                QuestionText = "What does HTTPS protect?",

                OptionA = "Only images",

                OptionB = "Browser-server communication",

                OptionC = "The keyboard",

                OptionD = "Nothing",

                CorrectOption = "B",

                Subject = "Datasikkerhet", Difficulty = "Easy"

            },

            new Question {

                QuestionText = "What is the purpose of a firewall?",

                OptionA = "Speed up the CPU",

                OptionB = "Store passwords",

                OptionC = "Filter network traffic",

                OptionD = "Charge a laptop",

                CorrectOption = "C",

                Subject = "Datasikkerhet", Difficulty = "Medium"

            },

            new Question {

                QuestionText = "What is phishing?",

                OptionA = "A safe backup method",

                OptionB = "A type of monitor",

                OptionC = "A file format",

                OptionD = "A trick to obtain private data",

                CorrectOption = "D",

                Subject = "Datasikkerhet", Difficulty = "Hard"

            }

        );

        await db.SaveChangesAsync();

    }

}

 

app.Run();
