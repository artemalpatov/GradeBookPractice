using GradeBook.Domain;

namespace GradeBook.App;
internal record GradeRow(Guid Id, string? Student, string? Subject, int Value, string Date, string Comment);
internal record UserRow(Guid Id, string FullName, string Email, string Role, string? Class);
internal record AssignmentRow(Guid Id, string? Teacher, string? Subject, string? Class);

/// <summary>Placeholder main window: shows that the database and layers are connected.</summary>
public class MainForm : Form
{
    private readonly User _user;
    private readonly IUserRepository _users;         
    private readonly ISubjectRepository _subjects;
    private readonly ISchoolClassRepository _classes;
    private readonly GradeService _gradeService;
    private readonly UserService _userService;
    private readonly TeachingService _teachingService;
    private readonly EventHandler<Grade> _lowGradeHandler;

    private readonly DataGridView _assignmentsGrid = NewGrid();
    private readonly DataGridView _usersGrid = NewGrid();
    private readonly DataGridView _gradesGrid = NewGrid();
    private readonly TextBox _search = new() { PlaceholderText = "Search grades by student", Width = 160 };
    private readonly ComboBox _subjectFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private List<Grade> _gradeList = new();
    private List<User> _userList = new();
    private List<TeachingAssignment> _assignmentList = new();
    public bool LogoutRequested { get; private set; }

    public MainForm(User user, IUserRepository users, GradeService gradeService, ISubjectRepository subjects, ISchoolClassRepository classes, UserService userService, TeachingService teachingService)
    {
        _user = user;
        _users = users;
        _gradeService = gradeService;
        _subjects = subjects;
        _classes = classes;
        _userService = userService;
        _teachingService = teachingService;

        _lowGradeHandler = (_, g) =>
            MessageBox.Show(this, $"Notification: low grade ({g.Value}) was saved.", "Grade");
        _gradeService.LowGradeAdded += _lowGradeHandler;
        FormClosed += (_, _) => _gradeService.LowGradeAdded -= _lowGradeHandler;


        Text = $"Gradebook - {user.FullName}({user.Role})";
        Size = new Size(1000, 480);
        StartPosition = FormStartPosition.CenterScreen;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var usersTab = new TabPage("Users");
        var gradesTab = new TabPage("Grades");
        var teachingTab = new TabPage("Teaching");
        usersTab.Controls.Add(_usersGrid);
        gradesTab.Controls.Add(_gradesGrid);
        teachingTab.Controls.Add(_assignmentsGrid);

        if (user.CanManageUsers) tabs.TabPages.Add(usersTab);
        tabs.TabPages.Add(gradesTab);
        tabs.TabPages.Add(teachingTab);
        Controls.Add(tabs);

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        top.Controls.Add(new Label { Text = $"{user.FullName} ({user.Role})", AutoSize = true, Margin = new Padding(0, 6, 12, 0) });

        if (user.CanEditGrades) 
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

        if (user.CanManageUsers)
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


    // ---------- Helpers ----------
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

    private static void HideId(DataGridView grid)
    {
        if (grid.Columns["Id"] is { } column) column.Visible = false;
    }

    private async void Safe(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) when (ex is BusinessRuleException or ArgumentException)
        {
            MessageBox.Show(this, ex.Message, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            AppLog.Write(ex);
            var message = ex.InnerException?.Message ?? ex.Message;
            if (message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
                message = "A record with the same unique value already exists.";
            else if (message.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase))
                message = "This record is used by other data, so the operation is not allowed.";

            MessageBox.Show(this, $"Operation failed: {message}\nDetails were saved to error.log.",
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
        var selected = SelectedUser;
        if (selected is null) return;
        if (MessageBox.Show(this, "Are you sure you want to delete this user?", "Delete", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        await _userService.DeleteAsync(_user, selected);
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
        if (_user.CanManageUsers)
        {
            _userList = (await _userService.GetAllAsync(_user)).ToList();
            _usersGrid.DataSource = _userList
                .Select(u => new UserRow(u.Id, u.FullName, u.Email, u.Role.ToString(), (u as Student)?.Class?.Name))
                .ToList();
            HideId(_usersGrid);
        }

        var subjectId = (_subjectFilter.SelectedItem as Subject)?.Id;
        _gradeList = (await _gradeService.GetVisibleAsync(_user, _search.Text, subjectId)).ToList();
        _gradesGrid.DataSource = _gradeList
            .Select(g => new GradeRow(g.Id, g.Student?.FullName, g.Subject?.Name, g.Value,
                                      g.Date.ToShortDateString(), g.Comment))
            .ToList();
        HideId(_gradesGrid);

        _assignmentList = (await _teachingService.GetVisibleAsync(_user)).ToList();
        _assignmentsGrid.DataSource = _assignmentList
            .Select(a => new AssignmentRow(a.Id, a.Teacher?.FullName, a.Subject?.Name, a.Class?.Name))
            .ToList();
        HideId(_assignmentsGrid);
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

    private async Task AddAsync()
    {
        using var f = new GradeEditForm(_users, _subjects, null);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result is null) return;

        await _gradeService.AddAsync(_user, f.Result); 
        await LoadDataAsync();
    }

    private async Task EditAsync()
    {
        var grade = SelectedGrade;
        if (grade is null) return;
        if (!_gradeService.CanModify(_user, grade))
        {
            MessageBox.Show(this, "You cannot edit this grade.", "Grade");
            return;
        }

        using var f = new GradeEditForm(_users, _subjects, grade);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result is null) return;

        await _gradeService.UpdateAsync(_user, grade, f.Result);
        await LoadDataAsync();
    }

    private async Task DeleteAsync()
    {
        var grade = SelectedGrade;
        if (grade is null) return;
        if (!_gradeService.CanModify(_user, grade))
        {
            MessageBox.Show(this, "You cannot delete this grade.", "Grade");
            return;
        }
        if (MessageBox.Show(this, "Are you sure you want to delete this grade?", "Delete", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        await _gradeService.DeleteAsync(_user, grade);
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

        await _teachingService.AssignAsync(_user, f.Result);
        await LoadDataAsync();
    }

    private async Task DeleteAssignmentAsync()
    {
        var assignment = SelectedAssignment;
        if (assignment is null) return;
        if (MessageBox.Show(this, "Remove the selected assignment?", "Delete", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        await _teachingService.RemoveAsync(_user, assignment);
        await LoadDataAsync();
    }
}
