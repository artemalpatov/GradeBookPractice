using GradeBook.Domain;
using Microsoft.EntityFrameworkCore;
using static GradeBook.Domain.Grade;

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

    public async Task UpdateAsync(User user)
    {
        await using var db = _f.CreateDbContext();
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Id == user.Id);
        if (existing is null) return;

        existing.FullName = user.FullName;
        existing.Email = user.Email.Trim().ToLowerInvariant();
        if (existing is Student existingStudent && user is Student updatedStudent) existingStudent.ClassId = updatedStudent.ClassId;

        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(User user)
    {
        await using var db = _f.CreateDbContext();
        await db.Users.Where(u => u.Id == user.Id).ExecuteDeleteAsync();
    }

    public async Task<IReadOnlyList<User>> GetAllAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Users
            .Include(u => ((Student)u).Class)
            .OrderBy(u => u.FullName)
            .ToListAsync();
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        var e = email.Trim().ToLowerInvariant();
        await using var db = _f.CreateDbContext();
        return await db.Users.FirstOrDefaultAsync(u => u.Email == e);
    }

    public async Task<IReadOnlyList<Student>> GetStudentsAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Users.OfType<Student>().OrderBy(s => s.FullName).ToListAsync();
    }

    public async Task<IReadOnlyList<Teacher>> GetTeachersAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Users.OfType<Teacher>().OrderBy(t => t.FullName).ToListAsync();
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

    public async Task UpdateAsync(Grade grade)
    {
        await using var db = _f.CreateDbContext();
        var existing = await db.Grades.FirstOrDefaultAsync(g => g.Id == grade.Id);
        if (existing is null) return;
        existing.Value = grade.Value;
        existing.Date = grade.Date;
        existing.Comment = grade.Comment;
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Grade grade)
    {
        await using var db = _f.CreateDbContext();
        await db.Grades.Where(g => g.Id == grade.Id).ExecuteDeleteAsync();
    }

    public async Task<IReadOnlyList<Grade>> GetAllAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Grades.Include(g => g.Student).Include(g => g.Subject)
                              .OrderByDescending(g => g.Date).ToListAsync();
    }
}

public class SqlClassRepository : ISchoolClassRepository
{
    private readonly IDbContextFactory<GradeBookDbContext> _f;
    public SqlClassRepository(IDbContextFactory<GradeBookDbContext> f) => _f = f;
    public async Task AddAsync(SchoolClass schoolClass)
    {
        await using var db = _f.CreateDbContext();
        db.Classes.Add(schoolClass);
        await db.SaveChangesAsync();
    }
    public async Task<IReadOnlyList<SchoolClass>> GetAllAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.Classes.OrderBy(c => c.Name).ToListAsync();
    }
}

public class SqlTeachingAssignmentRepository : ITeachingAssignmentRepository
{
    private readonly IDbContextFactory<GradeBookDbContext> _f;
    public SqlTeachingAssignmentRepository(IDbContextFactory<GradeBookDbContext> f) => _f = f;
    
    public async Task AddAsync(TeachingAssignment assignment)
    {
        await using var db = _f.CreateDbContext();
        db.TeachingAssignments.Add(assignment);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<TeachingAssignment>> GetAllAsync()
    {
        await using var db = _f.CreateDbContext();
        return await db.TeachingAssignments.Include(a => a.Teacher).Include(a => a.Subject).Include(a => a.Class)
                                           .OrderBy(a => a.Teacher!.FullName).ThenBy(a => a.Subject!.Name).ToListAsync();
    }

    public async Task DeleteAsync(TeachingAssignment assignment)
    {
        await using var db = _f.CreateDbContext();
        await db.TeachingAssignments.Where(a => a.Id == assignment.Id).ExecuteDeleteAsync();
    }

    public async Task<bool> ExistsAsync(Guid teacherId, Guid subjectId, Guid classId)
    {
        await using var db = _f.CreateDbContext();
        return await db.TeachingAssignments.AnyAsync(a => a.TeacherId == teacherId && a.SubjectId == subjectId && a.ClassId == classId);
    }
}
