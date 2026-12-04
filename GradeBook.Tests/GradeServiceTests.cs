using GradeBook.Domain;
using Xunit;
using static GradeBook.Domain.Grade;

namespace GradeBook.Tests;

public class GradeServiceTests
{
    private readonly FakeGradeRepository _grades = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeAssignmentRepository _assignments = new();

    private readonly Teacher _teacher = new() { FullName = "Test Teacher" };
    private readonly Teacher _otherTeacher = new() { FullName = "Other Teacher" };
    private readonly Admin _admin = new() { FullName = "Test Admin" };
    private readonly SchoolClass _class10A = new() { Name = "10A" };
    private readonly Subject _math = new() { Name = "Math" };
    private readonly Student _student;

    public GradeServiceTests()
    {
        _student = new Student { FullName = "Test Student", ClassId = _class10A.Id };
        _users.Items.AddRange(new User[] { _teacher, _otherTeacher, _admin, _student });
        _assignments.Items.Add(new TeachingAssignment { TeacherId = _teacher.Id, SubjectId = _math.Id, ClassId = _class10A.Id });
    }

    private GradeService Create() => new(_grades, _users, _assignments);

    private Grade NewGrade(int value = 8) =>
        new() { StudentId = _student.Id, SubjectId = _math.Id, Value = value };

    [Fact]
    public async Task Teacher_CanGrade_OwnClassAndSubject()
    {
        await Create().AddAsync(_teacher, NewGrade());

        var saved = Assert.Single(_grades.Items);
        Assert.Equal(_teacher.Id, saved.TeacherId);  
    }

    [Fact]
    public async Task Teacher_CannotGrade_SubjectHeDoesNotTeach()
    {
        var grade = new Grade { StudentId = _student.Id, SubjectId = Guid.NewGuid(), Value = 8 };
        await Assert.ThrowsAsync<BusinessRuleException>(() => Create().AddAsync(_teacher, grade));
        Assert.Empty(_grades.Items);
    }

    [Fact]
    public async Task Teacher_CannotGrade_StudentWithoutClass()
    {
        var noClass = new Student { FullName = "No Class Student" };
        _users.Items.Add(noClass);
        var grade = new Grade { StudentId = noClass.Id, SubjectId = _math.Id, Value = 8 };

        await Assert.ThrowsAsync<BusinessRuleException>(() => Create().AddAsync(_teacher, grade));
    }

    [Fact]
    public async Task Admin_CanGrade_WithoutAssignment()
    {
        await Create().AddAsync(_admin, NewGrade());
        Assert.Single(_grades.Items);
    }

    [Fact]
    public async Task Student_CannotAddGrade()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => Create().AddAsync(_student, NewGrade()));
    }

    [Fact]
    public async Task LowGrade_RaisesEvent()
    {
        var svc = Create();
        Grade? received = null;
        svc.LowGradeAdded += (_, g) => received = g;

        await svc.AddAsync(_teacher, NewGrade(3));

        Assert.NotNull(received);
        Assert.Equal(3, received!.Value);
    }

    [Fact]
    public async Task NormalGrade_DoesNotRaiseEvent()
    {
        var svc = Create();
        var raised = false;
        svc.LowGradeAdded += (_, _) => raised = true;

        await svc.AddAsync(_teacher, NewGrade(9));

        Assert.False(raised);
    }

    [Fact]
    public async Task Teacher_CannotDelete_AnotherTeachersGrade_ButAdminCan()
    {
        var svc = Create();
        var grade = NewGrade();
        grade.TeacherId = _otherTeacher.Id;
        _grades.Items.Add(grade);

        await Assert.ThrowsAsync<BusinessRuleException>(() => svc.DeleteAsync(_teacher, grade));
        await svc.DeleteAsync(_admin, grade);
        Assert.Empty(_grades.Items);
    }

    [Fact]
    public async Task GetVisible_DependsOnRole()
    {
        var otherStudent = new Student { FullName = "Other Student" };
        _grades.Items.Add(new Grade { StudentId = _student.Id, SubjectId = _math.Id, TeacherId = _teacher.Id, Value = 9 });
        _grades.Items.Add(new Grade { StudentId = otherStudent.Id, SubjectId = _math.Id, TeacherId = _otherTeacher.Id, Value = 7 });
        var svc = Create();

        Assert.Single(await svc.GetVisibleAsync(_student, null, null));  
        Assert.Single(await svc.GetVisibleAsync(_teacher, null, null));   
        Assert.Equal(2, (await svc.GetVisibleAsync(_admin, null, null)).Count);
    }

    [Fact]
    public async Task DatabaseFailure_Propagates()
    {
        _grades.FailOnAdd = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().AddAsync(_teacher, NewGrade()));
    }
}