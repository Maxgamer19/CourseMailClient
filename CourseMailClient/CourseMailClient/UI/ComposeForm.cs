using CourseMailClient.Core;
using CourseMailClient.Mail;
using CourseMailClient.Mail.Sending;
using CourseMailClient.Models;
using CourseMailClient.Services;

namespace CourseMailClient.UI;

public class ComposeForm : Form
{
    private readonly Account account;
    private readonly IAccountService accountService;
    private readonly IMailSendService sendService;
    private readonly IDraftService draftService;
    private readonly IAttachmentService attachmentService;

    private readonly TextBox toBox = new() { Dock = DockStyle.Fill };
    private readonly TextBox ccBox = new() { Dock = DockStyle.Fill };
    private readonly TextBox subjectBox = new() { Dock = DockStyle.Fill };
    private readonly TextBox categoryBox = new() { Width = 160 };
    private readonly ComboBox importanceBox = new() { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox bodyBox = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        AcceptsReturn = true,
        AcceptsTab = true
    };
    private readonly ListBox attachmentList = new() { Dock = DockStyle.Fill };
    private readonly Button sendButton = new() { Text = "Надіслати", AutoSize = true };
    private readonly ToolStripStatusLabel statusLabel = new();

    private int draftId;

    public ComposeForm(ServiceBus bus, Account account, EmailMessage initial = null)
    {
        this.account = account;
        accountService = bus.Resolve<IAccountService>();
        sendService = bus.Resolve<IMailSendService>();
        draftService = bus.Resolve<IDraftService>();
        attachmentService = bus.Resolve<IAttachmentService>();

        Text = "Новий лист";
        Size = new Size(760, 620);
        StartPosition = FormStartPosition.CenterParent;

        importanceBox.Items.AddRange(new object[] { "Низька", "Звичайна", "Висока" });
        importanceBox.SelectedIndex = 1;

        BuildLayout();

        if (initial != null)
            Fill(initial);
    }

    private void BuildLayout()
    {
        var header = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, AutoSize = true, Padding = new Padding(8) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddHeaderRow(header, "Від:", new Label { Text = $"{account.DisplayName} <{account.Email}>", AutoSize = true });
        AddHeaderRow(header, "Кому:", toBox);
        AddHeaderRow(header, "Копія:", ccBox);
        AddHeaderRow(header, "Тема:", subjectBox);

        var options = new FlowLayoutPanel { AutoSize = true };
        options.Controls.Add(new Label { Text = "Важливість:", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
        options.Controls.Add(importanceBox);
        options.Controls.Add(new Label { Text = "Категорія:", AutoSize = true, Margin = new Padding(12, 6, 0, 0) });
        options.Controls.Add(categoryBox);
        AddHeaderRow(header, "", options);

        var hint = new Label
        {
            Text = "Кілька адрес розділяйте комою",
            AutoSize = true,
            ForeColor = Color.DimGray
        };
        AddHeaderRow(header, "", hint);

        var attachButton = new Button { Text = "Прикріпити...", AutoSize = true };
        var removeButton = new Button { Text = "Прибрати", AutoSize = true };
        attachButton.Click += OnAttach;
        removeButton.Click += (s, e) =>
        {
            if (attachmentList.SelectedItem != null)
                attachmentList.Items.Remove(attachmentList.SelectedItem);
        };

        var attachmentButtons = new FlowLayoutPanel { Dock = DockStyle.Right, FlowDirection = FlowDirection.TopDown, AutoSize = true };
        attachmentButtons.Controls.Add(attachButton);
        attachmentButtons.Controls.Add(removeButton);

        var attachmentPanel = new GroupBox { Text = "Вкладення", Dock = DockStyle.Bottom, Height = 110 };
        attachmentPanel.Controls.Add(attachmentList);
        attachmentPanel.Controls.Add(attachmentButtons);

        var draftButton = new Button { Text = "Зберегти чернетку", AutoSize = true };
        var closeButton = new Button { Text = "Закрити", AutoSize = true };
        sendButton.Click += OnSend;
        draftButton.Click += OnSaveDraft;
        closeButton.Click += (s, e) => Close();

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(4) };
        buttons.Controls.Add(closeButton);
        buttons.Controls.Add(draftButton);
        buttons.Controls.Add(sendButton);

        var status = new StatusStrip();
        status.Items.Add(statusLabel);

        var bodyPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 8, 0) };
        bodyPanel.Controls.Add(bodyBox);

        Controls.Add(bodyPanel);
        Controls.Add(attachmentPanel);
        Controls.Add(header);
        Controls.Add(buttons);
        Controls.Add(status);
    }

    private static void AddHeaderRow(TableLayoutPanel table, string caption, Control control)
    {
        int row = table.RowCount;
        table.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        table.Controls.Add(control, 1, row);
        table.RowCount++;
    }

    private void Fill(EmailMessage message)
    {
        draftId = message.Id;
        toBox.Text = string.Join(", ", message.To);
        ccBox.Text = string.Join(", ", message.Cc);
        subjectBox.Text = message.Subject;
        bodyBox.Text = message.Body;
        categoryBox.Text = message.Category;
        importanceBox.SelectedIndex = (int)message.Importance;
        foreach (var attachment in message.Attachments)
            attachmentList.Items.Add(attachment);

        if (message.Id != 0)
            Text = "Чернетка: " + (message.Subject == "" ? "(без теми)" : message.Subject);
        else if (message.Subject.StartsWith("Re:"))
            Text = "Відповідь: " + message.Subject;
    }

    private EmailMessageBuilder CollectBuilder()
    {
        var builder = new EmailMessageBuilder()
            .SetFrom(account.Email)
            .SetSubject(subjectBox.Text)
            .SetBody(bodyBox.Text)
            .SetImportance((Importance)importanceBox.SelectedIndex)
            .SetCategory(categoryBox.Text);

        foreach (var address in SplitAddresses(toBox.Text))
            builder.AddTo(address);
        foreach (var address in SplitAddresses(ccBox.Text))
            builder.AddCc(address);
        foreach (AttachmentInfo attachment in attachmentList.Items)
            builder.AddAttachment(attachment);

        return builder;
    }

    private static IEnumerable<string> SplitAddresses(string text)
    {
        return text.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private void OnAttach(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Multiselect = true, Title = "Оберіть файли" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        foreach (var path in dialog.FileNames)
        {
            try
            {
                attachmentList.Items.Add(attachmentService.AddAttachment(path));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Вкладення", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void OnSaveDraft(object sender, EventArgs e)
    {
        try
        {
            var draft = CollectBuilder().BuildDraft();
            draft.Id = draftId;
            draftId = draftService.SaveDraft(draft, account.Id);
            statusLabel.Text = $"Чернетку збережено о {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не вдалося зберегти чернетку: " + ex.Message, "Помилка",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void OnSend(object sender, EventArgs e)
    {
        EmailMessage message;
        try
        {
            message = CollectBuilder().Build();
        }
        catch (MessageValidationException ex)
        {
            MessageBox.Show(this, ex.Message, "Перевірте лист", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var password = accountService.GetPassword(account.Id) ?? InputDialog.AskPassword(this, account.Email);
        if (password == null)
            return;

        message.Id = draftId;
        sendButton.Enabled = false;
        statusLabel.Text = "Надсилання...";

        try
        {
            await sendService.SendAsync(message, account, password);
            accountService.RememberPassword(account.Id, password);
            MessageBox.Show(this, "Лист надіслано.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (AttachmentLimitException ex)
        {
            MessageBox.Show(this, ex.Message, "Завеликі вкладення", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Лист не надіслано", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            sendButton.Enabled = true;
            statusLabel.Text = "";
        }
    }
}
