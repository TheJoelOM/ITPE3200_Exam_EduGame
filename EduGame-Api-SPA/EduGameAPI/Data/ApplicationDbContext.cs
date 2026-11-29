using EduGameAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EduGameAPI.Data
{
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
            builder.Entity<Adventure>().HasMany(adventure => adventure.Subjects)
                .WithMany(subject => subject.Adventures)
                .UsingEntity("AdventureSubject");
        }
    }
}
