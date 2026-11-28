using GradeBook.Domain;

namespace GradeBook.App;

/// <summary>Placeholder main window: shows that the database and layers are connected.</summary>
public class MainForm : Form
{
    private readonly IUserRepository _users;
    private readonly IGradeRepository _grades;
    private readonly User _user;
    private readonly DataGridView _usersGrid = NewGrid();
    private readonly DataGridView _gradesGrid = NewGrid();
    public bool LogoutRequested { get; private set; }

    public MainForm(User user, IUserRepository users, IGradeRepository grades)
    {
        _user = user;
        _users = users;
        _grades = grades;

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
        Controls.Add(tabs);

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        top.Controls.Add(new Label { Text = $"{user.FullName} ({user.Role})", AutoSize = true, Margin = new Padding(0, 6, 12, 0) });
        var logout = new Button { Text = "Log out", AutoSize = true };
        logout.Click += (_, _) => { LogoutRequested = true; Close(); };
        top.Controls.Add(logout);
        Controls.Add(top);

        Load += async (_, _) => await LoadDataAsync();
    }

    private static DataGridView NewGrid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };

    private async Task LoadDataAsync()
    {
        try
        {
            var users = await _users.GetAllAsync();
            _usersGrid.DataSource = users.Select(u => new { u.FullName, u.Email, Role = u.Role.ToString() }).ToList();

            var grades = await _grades.GetAllAsync();
            if (_user.Role == Role.Student) grades = grades.Where(g => g.StudentId == _user.Id).ToList();
            if (_user.Role == Role.Teacher) grades = grades.Where(g => g.TeacherId == _user.Id).ToList();
            _gradesGrid.DataSource = grades.Select(g => new
            {
                Student = g.Student?.FullName, Subject = g.Subject?.Name, g.Value, Date = g.Date.ToShortDateString()
            }).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.InnerException?.Message ?? ex.Message, "Error");
        }
    }
}
