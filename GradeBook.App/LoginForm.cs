using GradeBook.Domain;

namespace GradeBook.App;

public class LoginForm : Form
{
    private readonly AuthService _auth;
    private readonly TextBox _email = new() { Width = 220 };
    private readonly TextBox _password = new() { Width = 220, UseSystemPasswordChar = true };

    public User? LoggedIn { get; private set; }

    public LoginForm(AuthService auth)
    {
        _auth = auth;
        Text = "Login";
        ClientSize = new Size(320, 150);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var ok = new Button { Text = "Sign In", Left = 100, Top = 100, Width = 100 };
        ok.Click += async (_, _) => await SignInAsync();

        Controls.Add(new Label { Text = "Email:", Left = 10, Top = 15, Width = 80 });
        _email.Left = 90; _email.Top = 12;
        Controls.Add(_email);
        Controls.Add(new Label { Text = "Password:", Left = 10, Top = 55, Width = 80 });
        _password.Left = 90; _password.Top = 52;
        Controls.Add(_password);
        Controls.Add(ok);
        AcceptButton = ok;
    }

    private async Task SignInAsync()
    {
        try
        {
            var user = await _auth.LoginAsync(_email.Text, _password.Text);
            if (user is null)
            {
                MessageBox.Show(this, "Invalid email or password.", "Login");
                return;
            }
            SessionManager.Save(user.Email);
            LoggedIn = user;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Login failed: " + (ex.InnerException?.Message ?? ex.Message), "Login");
        }
    }
}
