using System.Text.RegularExpressions;
using GradeBook.Domain;
using Microsoft.EntityFrameworkCore;

namespace GradeBook.App
{
    public partial class UserEditForm : Form
    {
        private readonly IUserRepository _users;
        private readonly User? _existing;
        private readonly TextBox _name = new() { Width = 220 };
        private readonly TextBox _email = new() { Width = 220 };
        private readonly TextBox _password = new() { Width = 220, UseSystemPasswordChar = true };
        private readonly ComboBox _role = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly TextBox _className = new() { Width = 220 };

        public User? Result { get; private set; }

        public UserEditForm(IUserRepository users, User? existing = null)
        {
             _users = users;
            _existing = existing;

            Text = existing is null ? "New User" : "Edit User";
            ClientSize = new Size(360, 270);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            _role.Items.AddRange(new object[] {Role.Student, Role.Teacher, Role.Admin});
            _role.SelectedIndex = 0;
            _role.SelectedIndexChanged += (_, _) => _className.Enabled = _role.SelectedItem is Role.Student && _existing is null;

            AddRow("Full Name:", _name, 15);
            AddRow("Email:", _email, 55);
            AddRow("Password:", _password, 95);
            AddRow("Role:", _role, 135);
            AddRow("Class Name:", _className, 175);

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
                if (_existing is Student st) _className.Text = st.ClassName;

                _password.Enabled = false;
                _role.Enabled = false;
                _className.Enabled = _existing is Student;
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

                if (_existing is not null)
                {
                    _existing.FullName = name;
                    _existing.Email = email;
                    if (_existing is Student st) st.ClassName = _className.Text.Trim();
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
                        _ => new Student { ClassName = _className.Text.Trim() }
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
