using GradeBook.Domain;
using static GradeBook.Domain.Grade;

namespace GradeBook.App
{
    public partial class AssignmentForm : Form
    {
        private readonly IUserRepository _users;
        private readonly ISubjectRepository _subjects;
        private readonly ISchoolClassRepository _classes;
        private readonly ComboBox _teacher = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly ComboBox _subject = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly ComboBox _class = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };

        public TeachingAssignment? Result { get; private set; }

        public AssignmentForm(IUserRepository users, ISubjectRepository subjects, ISchoolClassRepository classes)
        {
            _users = users;
            _subjects = subjects;
            _classes = classes;
            
            Text = "Assign teacher";
            ClientSize = new Size(340, 190);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            AddRow("Teacher:", _teacher, 15);
            AddRow("Subject", _subject, 55);
            AddRow("Class", _class, 95);

            var save = new Button { Text = "Save", Left = 100, Top = 145, Width = 80 };
            save.Click += (_, _) => OnSave();
            var cancel = new Button { Text = "Cancel", Left = 190, Top = 145, Width = 80 };
            Controls.Add(save);
            Controls.Add(cancel);
            AcceptButton = save;
            CancelButton = cancel;

            Load += async (_, _) => await LoadListsAsync();
        }

        private void AddRow(string label, Control control, int top)
        {
            Controls.Add(new Label { Text = label, Left = 10, Top = top + 3, Width = 90 });
            control.Left = 105;
            control.Top = top;
            Controls.Add(control);
        }

        private async Task LoadListsAsync()
        {
            try
            {
                _teacher.Items.AddRange((await _users.GetTeachersAsync()).Cast<object>().ToArray());
                _subject.Items.AddRange((await _subjects.GetAllAsync()).Cast<object>().ToArray());
                _class.Items.AddRange((await _classes.GetAllAsync()).Cast<object>().ToArray());
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.InnerException?.Message ?? ex.Message, Text);
            }
        }

        private void OnSave()
        {
            if (_teacher.SelectedItem is not Teacher t ||
            _subject.SelectedItem is not Subject s ||
            _class.SelectedItem is not SchoolClass c)
            {
                MessageBox.Show(this, "Choose a teacher, a subject and a class.", Text);
                return;
            }

            Result = new TeachingAssignment { TeacherId = t.Id, SubjectId = s.Id, ClassId = c.Id };
            DialogResult = DialogResult.OK;
        }
    }
}
