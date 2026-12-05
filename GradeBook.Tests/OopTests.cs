using GradeBook.Domain;
using Xunit;

namespace GradeBook.Tests;

public class EncapsulationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public void FullName_TooShort_Throws(string name) =>
        Assert.Throws<ArgumentException>(() => new Student { FullName = name });

    [Theory]
    [InlineData("plain")]
    [InlineData("a@b")]
    public void Email_InvalidFormat_Throws(string email) =>
        Assert.Throws<ArgumentException>(() => new Teacher { Email = email });

    [Fact]
    public void Email_IsNormalized() =>
        Assert.Equal("test@school.lt", new Teacher { Email = "  Test@School.LT " }.Email);

    [Fact]
    public void SubjectAndClassName_CannotBeEmpty()
    {
        Assert.Throws<ArgumentException>(() => new Subject { Name = " " });
        Assert.Throws<ArgumentException>(() => new SchoolClass { Name = "" });
    }

    [Fact]
    public void GradeDate_InFuture_Throws() =>
        Assert.Throws<ArgumentException>(() => new Grade { Date = DateTime.Today.AddDays(1) });

    [Fact]
    public void GradeComment_TooLong_Throws() =>
        Assert.Throws<ArgumentException>(() => new Grade { Comment = new string('x', 201) });
}

public class PolymorphismTests
{
    private readonly Admin _admin = new();
    private readonly Teacher _teacher = new();
    private readonly Teacher _otherTeacher = new();
    private readonly Student _student = new();
    private readonly Student _otherStudent = new();

    private Grade MakeGrade() => new() { StudentId = _student.Id, TeacherId = _teacher.Id };

    [Fact]
    public void CanSeeGrade_IsDecidedByUserClass()
    {
        var grade = MakeGrade();

        Assert.True(_admin.CanSeeGrade(grade));
        Assert.True(_teacher.CanSeeGrade(grade));
        Assert.False(_otherTeacher.CanSeeGrade(grade));
        Assert.True(_student.CanSeeGrade(grade));
        Assert.False(_otherStudent.CanSeeGrade(grade));
    }

    [Fact]
    public void CanModifyGrade_IsDecidedByUserClass()
    {
        var grade = MakeGrade();

        Assert.True(_admin.CanModifyGrade(grade));
        Assert.True(_teacher.CanModifyGrade(grade));
        Assert.False(_otherTeacher.CanModifyGrade(grade));
        Assert.False(_student.CanModifyGrade(grade));
    }

    [Fact]
    public void OnlyAdmin_CanManageUsers()
    {
        Assert.True(_admin.CanManageUsers);
        Assert.False(_teacher.CanManageUsers);
        Assert.False(_student.CanManageUsers);
    }
}