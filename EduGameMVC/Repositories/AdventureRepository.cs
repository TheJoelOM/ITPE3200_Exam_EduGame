using EduGameMVC.Data;
using EduGameMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameMVC.Repositories;

public class AdventureRepository : IAdventureRepository
{
    private readonly ApplicationDbContext _context;
    public AdventureRepository(ApplicationDbContext context) => _context = context;

    public Task<List<Adventure>> GetAccessibleAsync(string ownerId, bool isAdmin) =>
        _context.Adventures.Include(a => a.AdventureSubjects).ThenInclude(link => link.Subject)
            .Where(a => a.IsShared || a.OwnerId == ownerId)
            .OrderBy(a => a.Name).ToListAsync();

    public Task<Adventure?> GetByIdAsync(int id) =>
        _context.Adventures.Include(a => a.AdventureSubjects).ThenInclude(link => link.Subject)
            .FirstOrDefaultAsync(a => a.Id == id);

    public Task<Adventure?> GetAccessibleByIdAsync(int id, string ownerId, bool isAdmin) =>
        _context.Adventures.Include(a => a.AdventureSubjects).ThenInclude(link => link.Subject)
            .FirstOrDefaultAsync(a => a.Id == id && (a.IsShared || a.OwnerId == ownerId));

    public Task<Adventure?> GetStandardAsync() =>
        _context.Adventures.Include(a => a.AdventureSubjects).ThenInclude(link => link.Subject)
            .FirstOrDefaultAsync(a => a.IsShared && a.Name == "Datasikkerhet");

    public async Task SaveAsync(Adventure adventure, IReadOnlyCollection<int> subjectIds)
    {
        var existing = adventure.Id == 0 ? null : await _context.Adventures
            .Include(a => a.AdventureSubjects).FirstOrDefaultAsync(a => a.Id == adventure.Id);

        if (existing == null)
        {
            foreach (var id in subjectIds.Distinct())
                adventure.AdventureSubjects.Add(new AdventureSubject { SubjectId = id });
            _context.Adventures.Add(adventure);
        }
        else
        {
            existing.Name = adventure.Name;
            var wanted = subjectIds.Distinct().ToHashSet();
            foreach (var link in existing.AdventureSubjects.Where(link => !wanted.Contains(link.SubjectId)).ToList())
                existing.AdventureSubjects.Remove(link);
            foreach (var id in wanted.Except(existing.AdventureSubjects.Select(link => link.SubjectId)))
                existing.AdventureSubjects.Add(new AdventureSubject { AdventureId = existing.Id, SubjectId = id });
        }
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var adventure = await _context.Adventures.FindAsync(id);
        if (adventure == null) return;
        _context.Adventures.Remove(adventure);
        await _context.SaveChangesAsync();
    }
}
