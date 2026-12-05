using GradeBook.Domain;

namespace GradeBook.App
{
    public partial class GradeEditForm : Form
    {
        private readonly IUserRepository _users;
        private readonly ISubjectRepository _subjects;
        private readonly Grade? _existing;

        private readonly ComboBox _student = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly ComboBox _subject = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly NumericUpDown _value = new() { Minimum = 1, Maximum = 10, Value = 10, Width = 220 };
        private readonly DateTimePicker _date = new() { MaxDate = DateTime.Today, Value = DateTime.Today, Width = 220 };
        private readonly TextBox _comment = new() { MaxLength = 200, Width = 200 };

        public Grade? Result { get; private set; }

        public GradeEditForm(IUserRepository users, ISubjectRepository subjects, Grade? existing)
        {
            _users = users;
            _subjects = subjects;
            _existing = existing;
            
            Text = existing is null ? "Add Grade" : "Edit Grade";
            ClientSize = new Size(340, 260);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            AddRow("Student", _student, 15);
            AddRow("Subject", _subject, 55);
            AddRow("Grade", _value, 95);
            AddRow("Date", _date, 135);
            AddRow("Comment", _comment, 175);

            var save = new Button { Text = "Save", Left = 100, Top = 215, Width = 80 };
            save.Click += (_, _) => OnSave();
            var cancel = new Button { Text = "Cancel", Left = 190, Top = 215, Width = 80, DialogResult = DialogResult.Cancel };
            Controls.Add(save);
            Controls.Add(cancel);
            AcceptButton = save;
            CancelButton = cancel;

            Load += async(_, _) => await LoadListsAsync();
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
                var students = await _users.GetStudentsAsync();
                var subjects = await _subjects.GetAllAsync();
                _student.Items.AddRange(students.Cast<object>().ToArray());
                _subject.Items.AddRange(subjects.Cast<object>().ToArray());

                if (_existing is null) return;

                _student.SelectedItem = students.FirstOrDefault(s => s.Id == _existing.StudentId);
                _subject.SelectedItem = subjects.FirstOrDefault(s => s.Id == _existing.SubjectId);
                _value.Value = _existing.Value;
                _date.Value = _existing.Date;
                _comment.Text = _existing.Comment;
                _student.Enabled = false;
                _subject.Enabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.InnerException?.Message ?? ex.Message, Text);
            }
        }

        private void OnSave()
        {
            if (_student.SelectedItem is not Student st || _subject.SelectedItem is not Subject sb)
            {
                MessageBox.Show(this, "Please select a student and a subject.", "Grade");
                return;
            }

            try
            {
                Result = new Grade
                {
                    Id = _existing?.Id ?? Guid.NewGuid(),
                    StudentId = st.Id,
                    SubjectId = sb.Id,
                    TeacherId = _existing?.TeacherId ?? Guid.Empty,   
                    Value = (int)_value.Value,
                    Date = _date.Value,
                    Comment = _comment.Text.Trim()
                };
                DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, "Grade");
            }
        }
    }
}
