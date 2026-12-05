using System.Text.RegularExpressions;

namespace GradeBook.Domain;

public enum Role { Admin, Teacher, Student }

// Hierarchy: User -> Admin / Teacher / Student
public abstract class User
{
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    private string _fullName = "";
    private string _email = "";

    public Guid Id { get; set; } = Guid.NewGuid();

    // Full name must be 3-60 characters
    public string FullName
    {
        get => _fullName;
        set
        {
            var v = value?.Trim() ?? "";
            if (v.Length is < 3 or > 60) throw new ArgumentException("Full name must be 3-60 characters.");
            _fullName = v;
        }
    }
    // Email must be a valid email format
    public string Email
    {
        get => _email;
        set
        {
            var v = value?.Trim() ?? "";
            if (!EmailPattern.IsMatch(v)) throw new ArgumentException("Email has an invalid format.");
            _email = v.ToLowerInvariant();   
        }
    }
    public string PasswordHash { get; set; } = "";
    public abstract Role Role { get; }
    public override string ToString() => FullName;

    public virtual bool CanEditGrades => false;
    public virtual bool CanManageUsers => false;
    public virtual bool CanSeeGrade(Grade g) => false;
    public virtual bool CanModifyGrade(Grade g) => false;
    public virtual bool CanSeeAssignment(TeachingAssignment a) => false;
}

public class Admin : User 
{ 
    public override Role Role => Role.Admin;
    public override bool CanEditGrades => true;
    public override bool CanManageUsers => true;
    public override bool CanSeeGrade(Grade g) => true;
    public override bool CanModifyGrade(Grade g) => true;
    public override bool CanSeeAssignment(TeachingAssignment a) => true;
}
public class Teacher : User 
{ 
    public override Role Role => Role.Teacher;
    public override bool CanEditGrades => true;
    public override bool CanSeeGrade(Grade g) => g.TeacherId == Id;      
    public override bool CanModifyGrade(Grade g) => g.TeacherId == Id;
    public override bool CanSeeAssignment(TeachingAssignment a) => a.TeacherId == Id;
}
public class Student : User
{
    public Guid? ClassId { get; set; }
    public SchoolClass? Class { get; set; }
    public override Role Role => Role.Student;
    public override bool CanSeeGrade(Grade g) => g.StudentId == Id;
    public override bool CanSeeAssignment(TeachingAssignment a) => ClassId != null && a.ClassId == ClassId;
}


// Base class for subjects and classes
public abstract class NamedEntity
{
    private string _name = "";
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name
    {
        get => _name;
        set
        {
            var v = value?.Trim() ?? "";
            if (v.Length is < 1 or > 50) throw new ArgumentException("Name must be 1-50 characters.");
            _name = v;
        }
    }
    public override string ToString() => Name;
}

public class Subject : NamedEntity { }
public class SchoolClass : NamedEntity { }

public class Grade
{
    private int _value;
    private DateTime _date = DateTime.Today;
    private string _comment = "";

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public Guid SubjectId { get; set; }
    public Guid TeacherId { get; set; }

    // Grade value must be between 1 and 10
    public int Value
    {
        get => _value;
        set => _value = value is >= 1 and <= 10
            ? value
            : throw new ArgumentException("Grade must be between 1 and 10.");
    }

    public DateTime Date
    {
        get => _date;
        set
        {
            if (value.Date > DateTime.Today) throw new ArgumentException("Grade date cannot be in the future.");
            _date = value.Date;
        }
    }

    public string Comment
    {
        get => _comment;
        set
        {
            var v = value?.Trim() ?? "";
            if (v.Length > 200) throw new ArgumentException("Comment is too long (max 200 characters).");
            _comment = v;
        }
    }

    public Student? Student { get; set; }
    public Subject? Subject { get; set; }
}

public class TeachingAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TeacherId { get; set; }
    public Guid SubjectId { get; set; }
    public Guid ClassId { get; set; }
    public Teacher? Teacher { get; set; }
    public Subject? Subject { get; set; }
    public SchoolClass? Class { get; set; }
}

