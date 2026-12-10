using CourseMailClient.Models;
using CourseMailClient.Services;

namespace CourseMailClient.UI;

public class AccountForm : Form
{
    private readonly IAutoConfigService autoConfig;

    private readonly TextBox emailBox = new() { Width = 260 };
    private readonly TextBox passwordBox = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly TextBox nameBox = new() { Width = 260 };
    private readonly TextBox signatureBox = new() { Width = 260, Height = 60, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly ComboBox protocolBox = new() { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label providerLabel = new() { AutoSize = true, MaximumSize = new Size(520, 0), ForeColor = Color.DimGray };
    private readonly ErrorProvider errors = new();

    private readonly ServerRow imapRow = new("IMAP");
    private readonly ServerRow pop3Row = new("POP3");
    private readonly ServerRow smtpRow = new("SMTP");

    public Account Account { get; private set; }
    public string Password => passwordBox.Text;

    public AccountForm(IAutoConfigService autoConfig)
    {
        this.autoConfig = autoConfig;

        Text = "Новий обліковий запис";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        protocolBox.Items.AddRange(new object[] { MailProtocol.Imap, MailProtocol.Pop3 });
        protocolBox.SelectedIndex = 0;

        var detectButton = new Button { Text = "Автоналаштування", AutoSize = true };
        detectButton.Click += (s, e) => DetectProvider(showMessages: true);
        emailBox.Leave += (s, e) => DetectProvider(showMessages: false);

        var main = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, Dock = DockStyle.Fill };
        AddRow(main, "Адреса e-mail:", emailBox, detectButton);
        AddRow(main, "Пароль:", passwordBox);
        AddRow(main, "Ім'я відправника:", nameBox);
        AddRow(main, "Підпис:", signatureBox);
        AddRow(main, "Отримувати через:", protocolBox);
        main.Controls.Add(providerLabel, 0, main.RowCount);
        main.SetColumnSpan(providerLabel, 3);
        main.RowCount++;

        var servers = new GroupBox { Text = "Сервери", AutoSize = true, Dock = DockStyle.Fill };
        var serverTable = new TableLayoutPanel { ColumnCount = 4, AutoSize = true, Dock = DockStyle.Fill };
        serverTable.Controls.Add(new Label { Text = "", AutoSize = true }, 0, 0);
        serverTable.Controls.Add(new Label { Text = "Хост", AutoSize = true }, 1, 0);
        serverTable.Controls.Add(new Label { Text = "Порт", AutoSize = true }, 2, 0);
        serverTable.Controls.Add(new Label { Text = "Захист", AutoSize = true }, 3, 0);
        imapRow.AddTo(serverTable, 1);
        pop3Row.AddTo(serverTable, 2);
        smtpRow.AddTo(serverTable, 3);
        servers.Controls.Add(serverTable);
        main.Controls.Add(servers, 0, main.RowCount);
        main.SetColumnSpan(servers, 3);
        main.RowCount++;

        var okButton = new Button { Text = "Зберегти", AutoSize = true };
        var cancelButton = new Button { Text = "Скасувати", AutoSize = true, DialogResult = DialogResult.Cancel };
        okButton.Click += OnSave;
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(okButton);
        main.Controls.Add(buttons, 0, main.RowCount);
        main.SetColumnSpan(buttons, 3);

        Controls.Add(main);
        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    private void DetectProvider(bool showMessages)
    {
        var email = emailBox.Text.Trim();
        if (email == "")
            return;

        var profile = autoConfig.Detect(email);
        if (profile == null)
        {
            providerLabel.Text = "Провайдер не відомий — введіть параметри серверів вручну.";
            protocolBox.Items.Clear();
            protocolBox.Items.AddRange(new object[] { MailProtocol.Imap, MailProtocol.Pop3 });
            protocolBox.SelectedIndex = 0;
            if (showMessages)
                MessageBox.Show(this, "Для цього домену немає готових налаштувань. Введіть параметри серверів вручну.",
                    "Автоналаштування", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        imapRow.Fill(profile.Imap);
        pop3Row.Fill(profile.Pop3);
        smtpRow.Fill(profile.Smtp);

        protocolBox.Items.Clear();
        foreach (var protocol in profile.SupportedProtocols)
            protocolBox.Items.Add(protocol);
        protocolBox.SelectedIndex = 0;

        providerLabel.Text = $"Знайдено налаштування {profile.Name}. {profile.Note}";
        if (nameBox.Text == "")
            nameBox.Text = email.Split('@')[0];
    }

    private void OnSave(object sender, EventArgs e)
    {
        errors.Clear();
        var email = emailBox.Text.Trim();

        int at = email.IndexOf('@');
        if (at <= 0 || at == email.Length - 1)
        {
            errors.SetError(emailBox, "Адреса має містити «@» і домен, наприклад name@gmail.com");
            return;
        }

        var protocol = (MailProtocol)protocolBox.SelectedItem;
        var incoming = protocol == MailProtocol.Imap ? imapRow : pop3Row;
        if (incoming.IsEmpty || smtpRow.IsEmpty)
        {
            MessageBox.Show(this, "Заповніть хост і порт для сервера отримання та SMTP.",
                "Обліковий запис", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Account = new Account
        {
            Email = email,
            DisplayName = nameBox.Text.Trim(),
            Signature = signatureBox.Text.Trim(),
            IncomingProtocol = protocol,
            Imap = imapRow.Read(),
            Pop3 = pop3Row.Read(),
            Smtp = smtpRow.Read()
        };

        DialogResult = DialogResult.OK;
        Close();
    }

    private static void AddRow(TableLayoutPanel table, string caption, Control control, Control extra = null)
    {
        int row = table.RowCount;
        table.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        table.Controls.Add(control, 1, row);
        if (extra != null)
            table.Controls.Add(extra, 2, row);
        table.RowCount++;
    }

    private class ServerRow
    {
        private readonly string name;
        private readonly TextBox host = new() { Width = 200 };
        private readonly NumericUpDown port = new() { Width = 70, Minimum = 0, Maximum = 65535 };
        private readonly ComboBox security = new() { Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };

        public ServerRow(string name)
        {
            this.name = name;
            security.Items.AddRange(new object[] { "SSL/TLS", "STARTTLS" });
            security.SelectedIndex = 0;
        }

        public bool IsEmpty => host.Text.Trim() == "" || port.Value == 0;

        public void AddTo(TableLayoutPanel table, int row)
        {
            table.Controls.Add(new Label { Text = name, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            table.Controls.Add(host, 1, row);
            table.Controls.Add(port, 2, row);
            table.Controls.Add(security, 3, row);
        }

        public void Fill(ServerSettings settings)
        {
            host.Text = settings?.Host ?? "";
            port.Value = settings?.Port ?? 0;
            security.SelectedIndex = settings?.Security == SecurityMode.StartTls ? 1 : 0;
        }

        public ServerSettings Read()
        {
            return new ServerSettings(host.Text.Trim(), (int)port.Value,
                security.SelectedIndex == 1 ? SecurityMode.StartTls : SecurityMode.SslTls);
        }
    }
}
