using GradeBook.Domain;
using static GradeBook.Domain.Grade;

namespace GradeBook.Tests;

public class FakeUserRepository : IUserRepository
{
    public List<User> Items { get; } = new();

    public Task AddAsync(User user) { Items.Add(user); return Task.CompletedTask; }
    public Task UpdateAsync(User user) => Task.CompletedTask;
    public Task DeleteAsync(User user) { Items.RemoveAll(u => u.Id == user.Id); return Task.CompletedTask; }
    public Task<IReadOnlyList<User>> GetAllAsync() => Task.FromResult<IReadOnlyList<User>>(Items.ToList());
    public Task<User?> GetByEmailAsync(string email) =>
        Task.FromResult<User?>(Items.FirstOrDefault(u => u.Email == email.Trim().ToLowerInvariant()));
    public Task<IReadOnlyList<Student>> GetStudentsAsync() =>
        Task.FromResult<IReadOnlyList<Student>>(Items.OfType<Student>().ToList());
    public Task<IReadOnlyList<Teacher>> GetTeachersAsync() =>
        Task.FromResult<IReadOnlyList<Teacher>>(Items.OfType<Teacher>().ToList());
    public Task<bool> AnyAsync() => Task.FromResult(Items.Count > 0);
}

public class FakeGradeRepository : IGradeRepository
{
    public List<Grade> Items { get; } = new();
    public bool FailOnAdd { get; set; }

    public Task AddAsync(Grade grade)
    {
        if (FailOnAdd) throw new InvalidOperationException("database is down");
        Items.Add(grade);
        return Task.CompletedTask;
    }
    public Task UpdateAsync(Grade grade) => Task.CompletedTask;
    public Task DeleteAsync(Grade grade) { Items.RemoveAll(g => g.Id == grade.Id); return Task.CompletedTask; }
    public Task<IReadOnlyList<Grade>> GetAllAsync() => Task.FromResult<IReadOnlyList<Grade>>(Items.ToList());
}

public class FakeAssignmentRepository : ITeachingAssignmentRepository
{
    public List<TeachingAssignment> Items { get; } = new();
    public Task AddAsync(TeachingAssignment assignment) { Items.Add(assignment); return Task.CompletedTask; }
    public Task DeleteAsync(TeachingAssignment assignment) { Items.RemoveAll(a => a.Id == assignment.Id); return Task.CompletedTask; }
    public Task<IReadOnlyList<TeachingAssignment>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<TeachingAssignment>>(Items.ToList());
    public Task<bool> ExistsAsync(Guid teacherId, Guid subjectId, Guid classId) =>
        Task.FromResult(Items.Any(a => a.TeacherId == teacherId && a.SubjectId == subjectId && a.ClassId == classId));
}