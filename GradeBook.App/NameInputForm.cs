using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace GradeBook.App;

public class NameInputForm : Form
{ 
    private readonly TextBox _name = new() { Width = 220, MaxLength = 50 };

    public string Value => _name.Text.Trim();

    public NameInputForm(string title, string label)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(360, 110);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        Controls.Add(new Label { Text = label, Left = 10, Top = 18, Width = 100 });
        _name.Left = 115;
        _name.Top = 15;
        Controls.Add(_name);

        var ok = new Button { Text = "OK", Left = 115, Top = 60, Width = 80  };
        ok.Click += (_, _) => 
        { 
            if (Value.Length == 0)
            {
                MessageBox.Show(this, "Name cannot be empty.", Text);
                return;
            }
            DialogResult = DialogResult.OK;
        };
        var cancel = new Button { Text = "Cancel", Left = 205, Top = 60, Width = 80, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }


}

