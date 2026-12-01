using System.Text.RegularExpressions;
using GradeBook.Domain;
using Microsoft.EntityFrameworkCore;

namespace GradeBook.App
{
    public partial class UserEditForm : Form
    {
        private readonly IUserRepository _users;
        private readonly ISchoolClassRepository _classes;
        private readonly User? _existing;
        private readonly TextBox _name = new() { Width = 220 };
        private readonly TextBox _email = new() { Width = 220 };
        private readonly TextBox _password = new() { Width = 220, UseSystemPasswordChar = true };
        private readonly ComboBox _role = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly ComboBox _class = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };

        public User? Result { get; private set; }

        public UserEditForm(IUserRepository users, ISchoolClassRepository classes, User? existing = null)
        {
             _users = users;
            _classes = classes;
            _existing = existing;

            Text = existing is null ? "New User" : "Edit User";
            ClientSize = new Size(360, 270);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            _role.Items.AddRange(new object[] {Role.Student, Role.Teacher, Role.Admin});
            _role.SelectedIndex = 0;
            _role.SelectedIndexChanged += (_, _) => UpdateClassEnabled();

            AddRow("Full Name:", _name, 15);
            AddRow("Email:", _email, 55);
            AddRow("Password:", _password, 95);
            AddRow("Role:", _role, 135);
            AddRow("Class:", _class, 175);

            var save = new Button { Text = existing is null ? "Create" : "Save", Left = 110, Width = 80, Top = 225 };
            save.Click += async (_, _) => await OnSaveAsync();
            var cancel = new Button { Text = "Cancel", Left = 200, Width = 80, Top = 225, DialogResult = DialogResult.Cancel };
            Controls.Add(save);
            Controls.Add(cancel);
            AcceptButton = save;
            CancelButton = cancel;

            if (_existing is not null)
            {
                _name.Text = _existing.FullName;
                _email.Text = _existing.Email;
                _role.SelectedItem = _existing.Role;

                _password.Enabled = false;   
                _role.Enabled = false;
            }
            UpdateClassEnabled();
            Load += async (_, _) => await LoadClassesAsync();
        }

        private void UpdateClassEnabled() => _class.Enabled = _role.SelectedItem is Role.Student;

        private async Task LoadClassesAsync()
        {
            try
            {
                var classes = await _classes.GetAllAsync();
                _class.Items.Clear();
                _class.Items.Add("(no class)");
                _class.Items.AddRange(classes.Cast<object>().ToArray());
                _class.SelectedIndex = 0;

                if (_existing is Student st && st.ClassId != null)
                    _class.SelectedItem = classes.FirstOrDefault(c => c.Id == st.ClassId);
            }
            catch (Exception ex)
            {
                Warn(ex.InnerException?.Message ?? ex.Message);
            }
        }

        private void AddRow(string label, Control control, int top)
        {
            Controls.Add(new Label { Text = label, Left = 10, Top = top + 3, Width = 90});
            control.Left = 105;
            control.Top = top;
            Controls.Add(control);
        }

        private async Task OnSaveAsync()
        {
            try
            {
                var name = _name.Text.Trim();
                var email = _email.Text.Trim().ToLowerInvariant();

                if (name.Length < 3) { Warn("Full name must be at least 3 characters long."); return; }
                if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) { Warn("Invalid email format."); return; }

                var userWithEmail = await _users.GetByEmailAsync(email);
                if (userWithEmail is not null && userWithEmail.Id != _existing?.Id)
                {
                    Warn("Email is already in use.");
                    return;
                }

                var classId = (_class.SelectedItem as SchoolClass)?.Id;

                if (_existing is not null)
                {
                    _existing.FullName = name;
                    _existing.Email = email;
                    if (_existing is Student st) st.ClassId = classId;
                    Result = _existing;
                }
                else
                {
                    if (_password.Text.Length < 6) { Warn("Password must be at least 6 characters long."); return; }

                    var role = (Role)_role.SelectedItem!;
                    User user = role switch
                    {
                        Role.Admin => new Admin(),
                        Role.Teacher => new Teacher(),
                        _ => new Student { ClassId = classId }
                    };
                    user.FullName = name;
                    user.Email = email;
                    user.PasswordHash = PasswordHasher.Hash(_password.Text);

                    Result = user;
                }
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Warn(ex.InnerException?.Message ?? ex.Message);
            }
        }

        private void Warn(string message) => MessageBox.Show(this, message, "New User");
    }
}
