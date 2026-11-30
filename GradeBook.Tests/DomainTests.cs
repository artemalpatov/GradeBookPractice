using GradeBook.Domain;
using Xunit;

namespace GradeBook.Tests;

public class GradeTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(-5)]
    public void Value_OutOfRange_Throws(int value)
    {
        Assert.Throws<ArgumentException>(() => new Grade { Value = value });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void Value_Boudaries_AreAccepted(int value)
    {
        var grade = new Grade { Value = value };
        Assert.Equal(value, grade.Value);
    }
}

public class PasswordHasherTests
{
    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var stored = PasswordHasher.Hash("secret123");
        Assert.True(PasswordHasher.Verify("secret123", stored));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var stored = PasswordHasher.Hash("secret123");
        Assert.False(PasswordHasher.Verify("wrong", stored));
    }

    [Fact]
    public void Hash_DoesNotContainPlainPassword()
    {
        Assert.DoesNotContain("secret123", PasswordHasher.Hash("secret123"));
    }

    [Fact]
    public void Hash_SamePasswordTwice_GivesDifferentResults()
    {
        Assert.NotEqual(PasswordHasher.Hash("secret123"), PasswordHasher.Hash("secret123"));
    }

    [Fact]
    public void Verify_MalformedStoredValue_ReturnsFalse()
    {
        Assert.False(PasswordHasher.Verify("secret123", "not-a-valid-hash"));
    }
}

public class PermissionTests
{
    [Fact]
    public void Admin_And_Teacher_CanEditGrades() =>
        Assert.True(new Admin().CanEditGrades && new Teacher().CanEditGrades);

    [Fact]
    public void Student_CannotEditGrades() =>
        Assert.False(new Student().CanEditGrades);

    [Fact]
    public void Roles_AreReportedByClass()
    {
        Assert.Equal(Role.Admin, new Admin().Role);
        Assert.Equal(Role.Student, new Student().Role);
        Assert.Equal(Role.Teacher, new Teacher().Role);
    }
}

public class ReportBuilderTests
{
    private static Grade MakeGrade(string student, string subject, int value) => new()
    {
        Student = new Student { FullName = student },
        Subject = new Subject { Name = subject },
        Value = value
    };

    [Fact]
    public void Average_IsCalculatedPerStudentAndSubject()
    {
        var grades = new[] { MakeGrade("Sasha", "Math", 4), MakeGrade("Sasha", "Math", 6), };

        var lines = ReportBuilder.AverageBySubject(grades);

        var line = Assert.Single(lines);
        Assert.Equal(5.0, line.Average);
        Assert.Equal(2, line.Count);
    }

    [Fact]
    public void DifferentSubjects_AreReportedSeparately()
    {
        var grades = new[] { MakeGrade("Sasha", "Math", 4), MakeGrade("Sasha", "Physics", 6), };

        Assert.Equal(2, ReportBuilder.AverageBySubject(grades).Count);
    }

    [Fact]
    public void NoGrades_GivesEmptyReport()
    {
        Assert.Empty(ReportBuilder.AverageBySubject(Array.Empty<Grade>()));
    }
}


