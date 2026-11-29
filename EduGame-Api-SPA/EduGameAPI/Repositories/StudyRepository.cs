using EduGameAPI.Data;
using EduGameAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace EduGameAPI.Repositories;

public class StudyRepository(ApplicationDbContext db)
{
    public Task<List<Subject>> ListSubjects(string owner) =>
        db.Subjects.AsNoTracking().Where(row => row.OwnerId == owner).OrderBy(row => row.Name).ToListAsync();

    public Task<List<Adventure>> ListAdventures(string owner) =>
        db.Adventures.AsNoTracking().Include(row => row.Subjects)
            .Where(row => row.OwnerId == owner).OrderBy(row => row.Name).ToListAsync();

    public Task<Subject?> FindSubject(int id, string owner) =>
        db.Subjects.SingleOrDefaultAsync(row => row.Id == id && row.OwnerId == owner);

    public Task<Adventure?> FindAdventure(int id, string owner) =>
        db.Adventures.Include(row => row.Subjects)
            .SingleOrDefaultAsync(row => row.Id == id && row.OwnerId == owner);

    public Task<List<Subject>> FindSubjects(int[] ids, string owner) =>
        db.Subjects.Where(row => row.OwnerId == owner && ids.Contains(row.Id)).ToListAsync();

    public async Task Add<T>(T row) where T : class
    {
        db.Set<T>().Add(row);
        await Save();
    }

    public async Task Delete<T>(T row) where T : class
    {
        db.Set<T>().Remove(row);
        await Save();
    }

    public Task<int> Save() => db.SaveChangesAsync();
}
