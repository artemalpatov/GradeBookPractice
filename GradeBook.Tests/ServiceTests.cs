using GradeBook.Domain;
using Xunit;

namespace GradeBook.Tests;

public class AuthServiceTests
{
    private readonly FakeUserRepository _users = new();

    public AuthServiceTests() =>
        _users.Items.Add(new Teacher
        {
            FullName = "Test Teacher",
            Email = "t@test.lt",
            PasswordHash = PasswordHasher.Hash("secret1")
        });

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsUser_EmailCaseInsensitive()
    {
        var user = await new AuthService(_users).LoginAsync("T@Test.lt", "secret1");
        Assert.NotNull(user);
    }

    [Theory]
    [InlineData("t@test.lt", "wrong")]
    [InlineData("unknown@test.lt", "secret1")]
    [InlineData("", "secret1")]
    [InlineData("t@test.lt", "")]
    public async Task Login_InvalidCredentials_ReturnsNull(string email, string password)
    {
        Assert.Null(await new AuthService(_users).LoginAsync(email, password));
    }
}

public class UserServiceTests
{
    private readonly FakeUserRepository _users = new();
    private readonly Admin _admin = new() { FullName = "Test Admin", Email = "admin@test.lt" };
    private readonly Teacher _teacher = new() { FullName = "Test Teacher", Email = "teacher@test.lt" };

    private UserService Create() => new(_users);

    [Fact]
    public async Task NonAdmin_CannotCreateUsers()
    {
        var user = new Student { FullName = "New Student", Email = "new@test.lt" };
        await Assert.ThrowsAsync<BusinessRuleException>(() => Create().CreateAsync(_teacher, user));
    }

    [Fact]
    public async Task Create_DuplicateEmail_Throws()
    {
        _users.Items.Add(_teacher);
        var duplicate = new Student { FullName = "Other Student", Email = "TEACHER@test.lt" };

        await Assert.ThrowsAsync<BusinessRuleException>(() => Create().CreateAsync(_admin, duplicate));
    }

    [Fact]
    public async Task Update_KeepingOwnEmail_IsAllowed()
    {
        _users.Items.Add(_teacher);
        await Create().UpdateAsync(_admin, _teacher);   
    }

    [Fact]
    public async Task Admin_CannotDeleteHimself_ButCanDeleteOthers()
    {
        _users.Items.Add(_admin);
        _users.Items.Add(_teacher);
        var svc = Create();

        await Assert.ThrowsAsync<BusinessRuleException>(() => svc.DeleteAsync(_admin, _admin));
        await svc.DeleteAsync(_admin, _teacher);

        Assert.DoesNotContain(_teacher, _users.Items);
    }
}

public class TeachingServiceTests
{
    private readonly FakeAssignmentRepository _assignments = new();
    private readonly SchoolClass _classA = new() { Name = "A" };
    private readonly SchoolClass _classB = new() { Name = "B" };
    private readonly Subject _math = new() { Name = "Math" };
    private readonly Subject _physics = new() { Name = "Physics" };
    private readonly Admin _admin = new() { FullName = "Test Admin" };
    private readonly Teacher _teacher = new() { FullName = "Test Teacher" };
    private readonly Teacher _other = new() { FullName = "Other Teacher" };

    public TeachingServiceTests()
    {
        _assignments.Items.Add(new TeachingAssignment { TeacherId = _teacher.Id, SubjectId = _math.Id, ClassId = _classA.Id });
        _assignments.Items.Add(new TeachingAssignment { TeacherId = _other.Id, SubjectId = _physics.Id, ClassId = _classB.Id });
    }

    private TeachingService Create() => new(_assignments);

    [Fact]
    public async Task Visibility_DependsOnUserClass()
    {
        var studentA = new Student { FullName = "Student A", ClassId = _classA.Id };
        var noClass = new Student { FullName = "No Class" };
        var svc = Create();

        Assert.Equal(2, (await svc.GetVisibleAsync(_admin)).Count);
        Assert.Single(await svc.GetVisibleAsync(_teacher));
        Assert.Single(await svc.GetVisibleAsync(studentA));
        Assert.Empty(await svc.GetVisibleAsync(noClass));
    }

    [Fact]
    public async Task Assign_Duplicate_Throws()
    {
        var duplicate = new TeachingAssignment { TeacherId = _teacher.Id, SubjectId = _math.Id, ClassId = _classA.Id };
        await Assert.ThrowsAsync<BusinessRuleException>(() => Create().AssignAsync(_admin, duplicate));
    }

    [Fact]
    public async Task Assign_NewOne_ByAdmin_Succeeds_ByTeacher_Throws()
    {
        var added = new TeachingAssignment { TeacherId = _teacher.Id, SubjectId = _physics.Id, ClassId = _classA.Id };

        await Assert.ThrowsAsync<BusinessRuleException>(() => Create().AssignAsync(_teacher, added));
        await Create().AssignAsync(_admin, added);

        Assert.Equal(3, _assignments.Items.Count);
    }
}