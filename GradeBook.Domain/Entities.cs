namespace GradeBook.Domain;

public enum Role { Admin, Teacher, Student }

// Hierarchy: User -> Admin / Teacher / Student
public abstract class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";   // TODO: real hashing when login is added
    public abstract Role Role { get; }
    public override string ToString() => FullName;
    public virtual bool CanEditGrades => false;
}

public class Admin : User { public override Role Role => Role.Admin; public override bool CanEditGrades => true; }
public class Teacher : User { public override Role Role => Role.Teacher; public override bool CanEditGrades => true; }
public class Student : User
{
    public Guid? ClassId { get; set; }
    public SchoolClass? Class { get; set; }
    public override Role Role => Role.Student;
}

public class SchoolClass
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public override string ToString() => Name;
}

public class Subject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public override string ToString() => Name;
}

public class Grade
{
    private int _value;

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public Guid SubjectId { get; set; }
    public Guid TeacherId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Comment { get; set; } = "";

    // Encapsulation example: invalid values are rejected
    public int Value
    {
        get => _value;
        set => _value = value is >= 1 and <= 10
            ? value
            : throw new ArgumentException("Grade must be between 1 and 10.");
    }

    public Student? Student { get; set; }
    public Subject? Subject { get; set; }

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
}
