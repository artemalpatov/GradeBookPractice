using GradeBook.Domain;
using static GradeBook.Domain.Grade;
using static System.ComponentModel.Design.ObjectSelectorEditor;

namespace GradeBook.App;
internal record GradeRow(Guid Id, string? Student, string? Subject, int Value, string Date, string Comment);
internal record UserRow(Guid Id, string FullName, string Email, string Role);
internal record AssignmentRow(Guid Id, string? Teacher, string? Subject, string? Class);

/// <summary>Placeholder main window: shows that the database and layers are connected.</summary>
public class MainForm : Form
{
    private readonly IUserRepository _users;
    private readonly IGradeRepository _grades;
    private readonly User _user;
    private readonly ISubjectRepository _subjects;
    private readonly ISchoolClassRepository _classes;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly DataGridView _assignmentsGrid = NewGrid();
    private readonly DataGridView _usersGrid = NewGrid();
    private readonly DataGridView _gradesGrid = NewGrid();
    private readonly TextBox _search = new() { PlaceholderText = "Search by student", Width = 160 };
    private readonly ComboBox _subjectFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private List<Grade> _gradeList = new();
    private List<User> _userList = new();
    private List<TeachingAssignment> _assignmentList = new();
    public bool LogoutRequested { get; private set; }

    public MainForm(User user, IUserRepository users, IGradeRepository grades, ISubjectRepository subjects, ISchoolClassRepository classes, ITeachingAssignmentRepository assignments)
    {
        _user = user;
        _users = users;
        _grades = grades;
        _subjects = subjects;
        _classes = classes;
        _assignments = assignments;

        Text = $"Gradebook - {user.FullName}({user.Role})";
        Size = new Size(800, 450);
        StartPosition = FormStartPosition.CenterScreen;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var usersTab = new TabPage("Users");
        var gradesTab = new TabPage("Grades");
        usersTab.Controls.Add(_usersGrid);
        gradesTab.Controls.Add(_gradesGrid);
        if (user.Role == Role.Admin) tabs.TabPages.Add(usersTab);
        tabs.TabPages.Add(gradesTab);

        var assignmentsTab = new TabPage("Teaching");
        assignmentsTab.Controls.Add(_assignmentsGrid);
        tabs.TabPages.Add(assignmentsTab);
        Controls.Add(tabs);

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        top.Controls.Add(new Label { Text = $"{user.FullName} ({user.Role})", AutoSize = true, Margin = new Padding(0, 6, 12, 0) });

        if (user.Role != Role.Student) 
            top.Controls.Add(_search);
        top.Controls.Add(_subjectFilter);
        top.Controls.Add(Btn("Search", () => Safe(LoadDataAsync)));
        top.Controls.Add(Btn("Reset", () => Safe(ResetFilterAsync)));

        _search.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            Safe(LoadDataAsync);
        };

        if (user.Role == Role.Admin)
        {
            top.Controls.Add(Btn("New user", () => Safe(NewUserAsync)));
            top.Controls.Add(Btn("Edit user", () => Safe(UpdateUserAsync)));
            top.Controls.Add(Btn("Delete user", () => Safe(DeleteUserAsync)));
            top.Controls.Add(Btn("New subject", () => Safe(NewSubjectAsync)));   
            top.Controls.Add(Btn("New class", () => Safe(NewClassAsync)));
            top.Controls.Add(Btn("Assign teacher", () => Safe(NewAssignmentAsync)));
            top.Controls.Add(Btn("Remove assignment", () => Safe(DeleteAssignmentAsync)));
        }

        if (user.CanEditGrades)
        {
            top.Controls.Add(Btn("Add", () => Safe(AddAsync)));
            top.Controls.Add(Btn("Edit", () => Safe(EditAsync)));   
            top.Controls.Add(Btn("Delete", () => Safe(DeleteAsync)));
        }
        top.Controls.Add(Btn("Report", OpenReport));
        top.Controls.Add(Btn("Logout", () => {LogoutRequested = true; Close(); }));  
        Controls.Add(top);

        Load += (_, _) => Safe(async () =>
        {
            await LoadSubjectsAsync();
            await LoadDataAsync();
        });
    }

    private static DataGridView NewGrid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };

    private static Button Btn(string text, Action OnClick)
    {
        var b = new Button { Text = text, AutoSize = true };
        b.Click += (_, _) => OnClick();
        return b;
    }

    private async void Safe(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.InnerException?.Message ?? ex.Message, "Error");
        }
    }


    // ---------- Users ----------
    private User? SelectedUser
    {
        get
        {
            var row = _usersGrid.CurrentRow?.DataBoundItem as UserRow;
            return row is null ? null : _userList.FirstOrDefault(u => u.Id == row.Id);
        }
    }

    private async Task NewUserAsync()
    {
        using var f = new UserEditForm(_users, _classes);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result is null) return;

        await _users.AddAsync(f.Result);
        await LoadDataAsync();
    }

    private async Task UpdateUserAsync()
    {
        var selected = SelectedUser;
        if(selected is null)
        {
            MessageBox.Show(this, "Please select a user.", "Users");
            return;
        }

        using var f = new UserEditForm(_users, _classes, selected);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result is null) return;

        await _users.UpdateAsync(f.Result);
        await LoadDataAsync();
    }

    private async Task DeleteUserAsync()
    {
        var user = SelectedUser;
        if (user is null) return;
        if (user.Id == _user.Id)
        {
            MessageBox.Show(this, "You cannot delete your own account.", "Users");
            return;
        }
        if (MessageBox.Show(this, "Are you sure you want to delete this user?", "Delete", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        await _users.DeleteAsync(user);
        await LoadDataAsync();
    }


    // ---------- Catalogs ----------
    private async Task NewSubjectAsync()
    {
        using var f = new NameInputForm("New subject", "Subject name");
        if (f.ShowDialog(this) != DialogResult.OK) return;

        await _subjects.AddAsync(new Subject { Name = f.Value });
        await LoadSubjectsAsync();   
    }

    private async Task NewClassAsync()
    {
        using var f = new NameInputForm("New class", "Class name");
        if (f.ShowDialog(this) != DialogResult.OK) return;

        await _classes.AddAsync(new SchoolClass { Name = f.Value });
    }


    // ---------- Report ----------
    private void OpenReport()
    {
        if (_gradeList.Count == 0)
        {
            MessageBox.Show(this, "No grades to report.", "Report");
            return;
        }

        using var f = new ReportForm(ReportBuilder.AverageBySubject(_gradeList));
        f.ShowDialog(this);
    }


    // ---------- Loading ----------
    private async Task LoadDataAsync()
    {
        try
        {
            var users = await _users.GetAllAsync();
            _usersGrid.DataSource = users.Select(u => new { u.FullName, u.Email, Role = u.Role.ToString() }).ToList();

            var grades = await _grades.GetAllAsync();
            if (_user.Role == Role.Student) grades = grades.Where(g => g.StudentId == _user.Id).ToList();
            if (_user.Role == Role.Teacher) grades = grades.Where(g => g.TeacherId == _user.Id).ToList();

            var name = _search.Text.Trim();
            if (name.Length > 0)
                grades = grades.Where(g => g.Student != null && g.Student.FullName.Contains(name, StringComparison.OrdinalIgnoreCase)).ToList();

            if (_subjectFilter.SelectedItem is Subject sb) grades = grades.Where(g => g.SubjectId == sb.Id).ToList();

            _gradeList = grades.ToList();

            _gradesGrid.DataSource = _gradeList
                .Select(g => new GradeRow(g.Id, g.Student?.FullName, g.Subject?.Name, g.Value, g.Date.ToShortDateString(), g.Comment))
                .ToList();
            if (_gradesGrid.Columns["Id"] is { } idColumn) idColumn.Visible = false;


            _userList = users.ToList();
            _usersGrid.DataSource = _userList
                .Select(u => new UserRow(u.Id, u.FullName, u.Email, u.Role.ToString()))
                .ToList();
            if (_usersGrid.Columns["Id"] is { } userIdColumn) userIdColumn.Visible = false;


            var assignments = await _assignments.GetAllAsync();
            if (_user.Role == Role.Teacher) 
                assignments = assignments.Where(a => a.TeacherId == _user.Id).ToList();
            if (_user is Student me)   
                assignments = assignments.Where(a => me.ClassId != null && a.ClassId == me.ClassId).ToList();

            _assignmentList = assignments.ToList();
            _assignmentsGrid.DataSource = _assignmentList
                .Select(a => new AssignmentRow(a.Id, a.Teacher?.FullName, a.Subject?.Name, a.Class?.Name))
                .ToList();
            if (_assignmentsGrid.Columns["Id"] is { } assignmentIdColumn) assignmentIdColumn.Visible = false;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.InnerException?.Message ?? ex.Message, "Error");
        }
    }

    private async Task LoadSubjectsAsync()
    {
        _subjectFilter.Items.Clear();
        _subjectFilter.Items.Add("All Subjects");
        _subjectFilter.Items.AddRange((await _subjects.GetAllAsync()).Cast<object>().ToArray());
        _subjectFilter.SelectedIndex = 0;
    }

    private async Task ResetFilterAsync()
    {
        _search.Clear();
        _subjectFilter.SelectedIndex = 0;
        await LoadDataAsync();
    }


    // ---------- Grades ----------
    private Grade? SelectedGrade
    {
        get
        {
            var row = _gradesGrid.CurrentRow?.DataBoundItem as GradeRow;
            return row is null ? null : _gradeList.FirstOrDefault(g => g.Id == row.Id);
        }
    }

    private bool CanModify(Grade g) => _user.Role == Role.Admin || g.TeacherId == _user.Id;

    private async Task AddAsync()
    {
        using var f = new GradeEditForm(_users, _subjects, null);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result is null) return;
        if (_user.Role == Role.Teacher && !await MayGradeAsync(f.Result.StudentId, f.Result.SubjectId))
        {
            MessageBox.Show(this, "You do not teach this subject to the student's class.", "Grade");
            return;
        }

        f.Result.TeacherId = _user.Id;
        await _grades.AddAsync(f.Result);
        await LoadDataAsync();
    }

    private async Task EditAsync()
    {
        var grade = SelectedGrade;
        if (grade is null) return;
        if (!CanModify(grade)) { MessageBox.Show(this, "You cannot edit this grade.", "Grade"); return; }

        using var f = new GradeEditForm(_users, _subjects, grade);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result is null) return;
        await _grades.UpdateAsync(f.Result);
        await LoadDataAsync();
    }

    private async Task DeleteAsync()
    {
        var grade = SelectedGrade;
        if (grade is null) return;
        if (!CanModify(grade)) { MessageBox.Show(this, "You cannot delete this grade.", "Grade"); return; }
        if (MessageBox.Show(this, "Are you sure you want to delete this grade?", "Delete", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        
        await _grades.DeleteAsync(grade);
        await LoadDataAsync();
    }

    // ---------- Assignments ----------
    private TeachingAssignment? SelectedAssignment
    {
        get
        {
            var row = _assignmentsGrid.CurrentRow?.DataBoundItem as AssignmentRow;
            return row is null ? null : _assignmentList.FirstOrDefault(a => a.Id == row.Id);
        }
    }

    private async Task NewAssignmentAsync()
    {
        using var f = new AssignmentForm(_users, _subjects, _classes);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result is null) return;

        var a = f.Result;
        if (await _assignments.ExistsAsync(a.TeacherId, a.SubjectId, a.ClassId))
        {
            MessageBox.Show(this, "This assignment already exists.", "Teaching");
            return;
        }

        await _assignments.AddAsync(a);
        await LoadDataAsync();
    }

    private async Task DeleteAssignmentAsync()
    {
        var assignment = SelectedAssignment;
        if (assignment is null) return;
        if (MessageBox.Show(this, "Remove the selected assignment?", "Delete", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        await _assignments.DeleteAsync(assignment);
        await LoadDataAsync();
    }

    /// <summary>Teacher may grade a student only if he teaches this subject to the student's class.</summary>
    private async Task<bool> MayGradeAsync(Guid studentId, Guid subjectId)
    {
        var student = (await _users.GetStudentsAsync()).FirstOrDefault(s => s.Id == studentId);
        if (student?.ClassId is not Guid classId) return false;
        return await _assignments.ExistsAsync(_user.Id, subjectId, classId);
    }
}
