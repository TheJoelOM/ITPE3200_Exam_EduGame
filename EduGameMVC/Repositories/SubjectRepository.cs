using EduGameMVC.Data;
using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.Repositories;

public class SubjectRepository : ISubjectRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SubjectRepository> _logger;

    public SubjectRepository(ApplicationDbContext context, ILogger<SubjectRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public Task<List<Subject>> GetAccessibleAsync(string ownerId, bool isAdmin) =>
        RepositoryErrorHandling.ReadAsync(_logger, nameof(SubjectRepository), "load accessible subjects", () =>
            _context.Subjects.Include(s => s.Questions).Where(s => s.IsShared || s.OwnerId == ownerId)
                .OrderBy(s => s.Name).ToListAsync());

    public Task<List<Subject>> GetOwnedAsync(string ownerId) =>
        RepositoryErrorHandling.ReadAsync(_logger, nameof(SubjectRepository), "load owned subjects", () =>
            _context.Subjects.Where(s => !s.IsShared && s.OwnerId == ownerId)
                .OrderBy(s => s.Name).ToListAsync());

    public Task<Subject?> GetByIdAsync(int id) =>
        RepositoryErrorHandling.ReadAsync(_logger, nameof(SubjectRepository), "load subject by id", () =>
            _context.Subjects.Include(s => s.Questions).Include(s => s.AdventureSubjects)
                .FirstOrDefaultAsync(s => s.Id == id));

    public Task<bool> AddAsync(Subject subject) =>
        RepositoryErrorHandling.WriteAsync(_logger, nameof(SubjectRepository), "add subject", async () =>
        {
            _context.Subjects.Add(subject);
            await _context.SaveChangesAsync();
        });

    public Task<bool> UpdateAsync(Subject subject) =>
        RepositoryErrorHandling.WriteAsync(_logger, nameof(SubjectRepository), "update subject", async () =>
        {
            _context.Subjects.Update(subject);
            await _context.SaveChangesAsync();
        });

    public async Task<SubjectDeleteResult> DeleteAsync(int id)
    {
        var subject = await RepositoryErrorHandling.ReadAsync(_logger, nameof(SubjectRepository), "load subject for deletion", () =>
            _context.Subjects.Include(s => s.Questions)
                .Include(s => s.AdventureSubjects).FirstOrDefaultAsync(s => s.Id == id));
        if (subject == null) return SubjectDeleteResult.NotFound;
        if (subject.Questions.Count > 0 || subject.AdventureSubjects.Count > 0)
            return SubjectDeleteResult.InUse;

        var deleted = await RepositoryErrorHandling.WriteAsync(_logger, nameof(SubjectRepository), "delete subject", async () =>
        {
            _context.Subjects.Remove(subject);
            await _context.SaveChangesAsync();
        });

        return deleted ? SubjectDeleteResult.Deleted : SubjectDeleteResult.Failed;
    }
}
