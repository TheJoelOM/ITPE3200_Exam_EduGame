using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace EduGameMVC.DAL
{
    /// <summary>
    /// Entity Framework database context. Inherits the Identity tables (users, roles) and adds the game tables.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<IdentityUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Question> Questions => Set<Question>();
        public DbSet<Subject> Subjects => Set<Subject>();
        public DbSet<Adventure> Adventures => Set<Adventure>();
        public DbSet<AdventureSubject> AdventureSubjects => Set<AdventureSubject>();
        public DbSet<AdventureBestRecord> AdventureBestRecords => Set<AdventureBestRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Many-to-many: Adventure <-> Subject through the AdventureSubject join table (composite key).
            modelBuilder.Entity<AdventureSubject>()
                .HasKey(link => new { link.AdventureId, link.SubjectId });

            // Deleting an adventure also deletes its subject links (cascade).
            modelBuilder.Entity<AdventureSubject>()
                .HasOne(link => link.Adventure)
                .WithMany(adventure => adventure.AdventureSubjects)
                .HasForeignKey(link => link.AdventureId)
                .OnDelete(DeleteBehavior.Cascade);

            // Restrict: a subject cannot be deleted while an adventure still uses it.
            modelBuilder.Entity<AdventureSubject>()
                .HasOne(link => link.Subject)
                .WithMany(subject => subject.AdventureSubjects)
                .HasForeignKey(link => link.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            // One-to-many: a subject has many questions. Restrict so questions are never deleted by accident.
            modelBuilder.Entity<Question>()
                .HasOne(question => question.Subject)
                .WithMany(subject => subject.Questions)
                .HasForeignKey(question => question.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            // Only one best-level record per player per adventure.
            modelBuilder.Entity<AdventureBestRecord>()
                .HasIndex(record => new { record.AdventureId, record.PlayerKey })
                .IsUnique();

            modelBuilder.Entity<AdventureBestRecord>()
                .HasOne(record => record.Adventure)
                .WithMany()
                .HasForeignKey(record => record.AdventureId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
