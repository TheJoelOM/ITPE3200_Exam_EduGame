using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace EduGameMVC.Data
{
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

            modelBuilder.Entity<AdventureSubject>()
                .HasKey(link => new { link.AdventureId, link.SubjectId });

            modelBuilder.Entity<AdventureSubject>()
                .HasOne(link => link.Adventure)
                .WithMany(adventure => adventure.AdventureSubjects)
                .HasForeignKey(link => link.AdventureId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AdventureSubject>()
                .HasOne(link => link.Subject)
                .WithMany(subject => subject.AdventureSubjects)
                .HasForeignKey(link => link.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Question>()
                .HasOne(question => question.Subject)
                .WithMany(subject => subject.Questions)
                .HasForeignKey(question => question.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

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
