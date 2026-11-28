# Electronic Gradebook - core

Open `GradeBook.slnx`, set **GradeBook.App** as startup project, press F5.

- GradeBook.Domain: entities (User -> Admin/Teacher/Student, Subject, Grade) and repository interfaces
- GradeBook.Infrastructure: EF Core + SQLite (DbContext, repositories)
- GradeBook.App: WinForms, composition root (Program.cs), placeholder main window

Next steps: login, services, forms (add/edit grade), search, report, validation, tests, documentation.
