using EduGameMVC.Data;
using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.Repositories;

public class SubjectRepository : ISubjectRepository
{
    private readonly ApplicationDbContext _context;
    public SubjectRepository(ApplicationDbContext context) => _context = context;

    public Task<List<Subject>> GetAccessibleAsync(string ownerId, bool isAdmin) =>
        _context.Subjects.Include(s => s.Questions).Where(s => s.IsShared || s.OwnerId == ownerId)
            .OrderBy(s => s.Name).ToListAsync();

    public Task<List<Subject>> GetOwnedAsync(string ownerId) =>
        _context.Subjects.Where(s => !s.IsShared && s.OwnerId == ownerId)
            .OrderBy(s => s.Name).ToListAsync();

    public Task<Subject?> GetByIdAsync(int id) =>
        _context.Subjects.Include(s => s.Questions).Include(s => s.AdventureSubjects)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task AddAsync(Subject subject)
    {
        _context.Subjects.Add(subject);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Subject subject)
    {
        _context.Subjects.Update(subject);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var subject = await _context.Subjects.Include(s => s.Questions)
            .Include(s => s.AdventureSubjects).FirstOrDefaultAsync(s => s.Id == id);
        if (subject == null || subject.Questions.Count > 0 || subject.AdventureSubjects.Count > 0) return false;
        _context.Subjects.Remove(subject);
        await _context.SaveChangesAsync();
        return true;
    }
}
