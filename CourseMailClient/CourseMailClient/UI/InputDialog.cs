namespace CourseMailClient.UI;

public class InputDialog : Form
{
    private readonly TextBox inputBox = new() { Dock = DockStyle.Top };

    public string Value => inputBox.Text;

    public InputDialog(string title, string prompt, string initialValue = "", bool isPassword = false)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(380, 120);
        Padding = new Padding(12);

        inputBox.Text = initialValue;
        inputBox.UseSystemPasswordChar = isPassword;

        var label = new Label { Text = prompt, Dock = DockStyle.Top, Height = 36 };
        var okButton = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 90 };
        var cancelButton = new Button { Text = "Скасувати", DialogResult = DialogResult.Cancel, Width = 90 };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 36
        };
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(okButton);

        Controls.Add(inputBox);
        Controls.Add(label);
        Controls.Add(buttons);

        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    public static string Ask(IWin32Window owner, string title, string prompt, string initialValue = "")
    {
        using var dialog = new InputDialog(title, prompt, initialValue);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Value : null;
    }

    public static string AskPassword(IWin32Window owner, string email)
    {
        using var dialog = new InputDialog("Пароль", $"Пароль для {email} (зберігається лише до закриття програми):",
            isPassword: true);
        return dialog.ShowDialog(owner) == DialogResult.OK && dialog.Value != "" ? dialog.Value : null;
    }
}
