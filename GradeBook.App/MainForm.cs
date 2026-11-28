using GradeBook.Domain;

namespace GradeBook.App;

/// <summary>Placeholder main window: shows that the database and layers are connected.</summary>
public class MainForm : Form
{
    private readonly IUserRepository _users;
    private readonly IGradeRepository _grades;
    private readonly DataGridView _usersGrid = NewGrid();
    private readonly DataGridView _gradesGrid = NewGrid();

    public MainForm(IUserRepository users, IGradeRepository grades)
    {
        _users = users;
        _grades = grades;

        Text = "Electronic Gradebook";
        Size = new Size(800, 450);
        StartPosition = FormStartPosition.CenterScreen;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var usersTab = new TabPage("Users");
        var gradesTab = new TabPage("Grades");
        usersTab.Controls.Add(_usersGrid);
        gradesTab.Controls.Add(_gradesGrid);
        tabs.TabPages.Add(usersTab);
        tabs.TabPages.Add(gradesTab);
        Controls.Add(tabs);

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
