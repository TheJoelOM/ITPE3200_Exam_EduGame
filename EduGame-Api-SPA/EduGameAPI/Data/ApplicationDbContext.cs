using EduGameAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EduGameAPI.Data
{
    /// <summary>
    /// Entity Framework database context with the Identity tables and the game tables.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<IdentityUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Question> Questions { get; set; } = null!;
        public DbSet<Subject> Subjects => Set<Subject>();
        public DbSet<Adventure> Adventures => Set<Adventure>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Many-to-many between Adventure and Subject. EF creates the join table "AdventureSubject".
            builder.Entity<Adventure>().HasMany(adventure => adventure.Subjects)
                .WithMany(subject => subject.Adventures)
                .UsingEntity("AdventureSubject");
        }
    }
}
