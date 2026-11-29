using GradeBook.Domain;

namespace GradeBook.App
{
    public partial class ReportForm : Form
    {
        public ReportForm(List<AverageLine> lines)
        {
            Text = "Report average grades";
            ClientSize = new Size(560, 360);
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                DataSource = lines
            };

            var close = new Button
            {
                Text = "Close",
                DialogResult = DialogResult.OK,
            };

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                Padding = new Padding(8)
            };
            bottom.Controls.Add(close);

            Controls.Add(grid);
            Controls.Add(bottom);
            AcceptButton = close;
        }
    }
}
