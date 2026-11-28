using GradeBook.Domain;
using Microsoft.EntityFrameworkCore;

namespace GradeBook.Infrastructure;

public class SqlUserRepository : IUserRepository
{
    private readonly IDbContextFactory<GradeBookDbContext> _f;
    public SqlUserRepository(IDbContextFactory<GradeBookDbContext> f) => _f = f;

    public async Task AddAsync(User user)
    {
        await using var db = _f.CreateDbContext();
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<User>> GetAllAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Users.OrderBy(u => u.FullName).ToListAsync();
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        var e = email.Trim().ToLowerInvariant();
        await using var db = _f.CreateDbContext();
        return await db.Users.FirstOrDefaultAsync(u => u.Email == e);
    }

    public async Task<bool> AnyAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Users.AnyAsync();
    }
}

public class SqlSubjectRepository : ISubjectRepository
{
    private readonly IDbContextFactory<GradeBookDbContext> _f;
    public SqlSubjectRepository(IDbContextFactory<GradeBookDbContext> f) => _f = f;

    public async Task AddAsync(Subject subject)
    {
        await using var db = _f.CreateDbContext();
        db.Subjects.Add(subject);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Subject>> GetAllAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Subjects.OrderBy(s => s.Name).ToListAsync();
    }
}

public class SqlGradeRepository : IGradeRepository
{
    private readonly IDbContextFactory<GradeBookDbContext> _f;
    public SqlGradeRepository(IDbContextFactory<GradeBookDbContext> f) => _f = f;

    public async Task AddAsync(Grade grade)
    {
        await using var db = _f.CreateDbContext();
        db.Grades.Add(grade);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Grade>> GetAllAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Grades.Include(g => g.Student).Include(g => g.Subject)
                              .OrderByDescending(g => g.Date).ToListAsync();
    }
}
