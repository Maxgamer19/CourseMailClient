using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using CourseMailClient.Core;
using CourseMailClient.Mail;
using CourseMailClient.Mail.Receiving;
using CourseMailClient.Models;
using CourseMailClient.Services;

namespace CourseMailClient.UI;

public class MainForm : Form
{
    private readonly ServiceBus bus;
    private readonly IAccountService accountService;
    private readonly IAutoConfigService autoConfig;
    private readonly IMailReceiveService receiveService;
    private readonly IMessageOrganizerService organizer;
    private readonly IAttachmentService attachmentService;

    private readonly TreeView folderTree = new() { Dock = DockStyle.Fill, HideSelection = false };
    private readonly ListView messageList = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false
    };
    private readonly Label subjectLabel = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6, 6, 6, 2) };
    private readonly Label infoLabel = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6, 0, 6, 6), ForeColor = Color.DimGray };
    private readonly WebBrowser previewBrowser = new()
    {
        Dock = DockStyle.Fill,
        ScriptErrorsSuppressed = true,
        IsWebBrowserContextMenuEnabled = false,
        AllowWebBrowserDrop = false
    };
    private readonly ListBox attachmentList = new() { Dock = DockStyle.Fill };
    private readonly Panel attachmentPanel = new() { Dock = DockStyle.Bottom, Height = 80, Visible = false };
    private readonly ToolStripButton fetchButton = new("Отримати пошту");
    private readonly Label statusLabel = new()
    {
        Dock = DockStyle.Bottom,
        Height = 26,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 0, 0, 0),
        BackColor = SystemColors.ControlLight
    };

    private Font boldFont;
    private Folder currentFolder;
    private EmailMessage currentMessage;

    public MainForm(ServiceBus bus)
    {
        this.bus = bus;
        accountService = bus.Resolve<IAccountService>();
        autoConfig = bus.Resolve<IAutoConfigService>();
        receiveService = bus.Resolve<IMailReceiveService>();
        organizer = bus.Resolve<IMessageOrganizerService>();
        attachmentService = bus.Resolve<IAttachmentService>();

        Text = "CourseMailClient — поштовий клієнт";
        Size = new Size(1200, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        boldFont = new Font(Font, FontStyle.Bold);
        subjectLabel.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

        BuildLayout();
    }

    private Account CurrentAccount
    {
        get
        {
            var node = folderTree.SelectedNode;
            while (node?.Parent != null)
                node = node.Parent;
            return node?.Tag as Account;
        }
    }

    private EmailMessage SelectedHeader =>
        messageList.SelectedItems.Count > 0 ? (EmailMessage)messageList.SelectedItems[0].Tag : null;

    private void BuildLayout()
    {
        var menu = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("Файл");
        fileMenu.DropDownItems.Add("Новий обліковий запис...", null, (s, e) => AddAccount());
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("Вихід", null, (s, e) => Close());
        var mailMenu = new ToolStripMenuItem("Лист");
        mailMenu.DropDownItems.Add("Написати", null, (s, e) => Compose());
        mailMenu.DropDownItems.Add("Відповісти", null, (s, e) => Reply());

        menu.Items.AddRange(new ToolStripItem[] { fileMenu, mailMenu });

        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(4) };
        fetchButton.Click += async (s, e) => await FetchMail();
        toolbar.Items.Add(fetchButton);
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(new ToolStripButton("Написати", null, (s, e) => Compose()));
        toolbar.Items.Add(new ToolStripButton("Відповісти", null, (s, e) => Reply()));

        messageList.Columns.Add("!", 28);
        messageList.Columns.Add("Від", 240);
        messageList.Columns.Add("Тема", 380);
        messageList.Columns.Add("Дата", 120);
        messageList.Columns.Add("Вкл.", 45);
        messageList.SelectedIndexChanged += (s, e) => ShowSelectedMessage();
        messageList.DoubleClick += (s, e) => OpenDraft();

        folderTree.AfterSelect += OnFolderSelected;

        var saveAttachmentButton = new Button { Text = "Зберегти...", Dock = DockStyle.Right, Width = 100 };
        saveAttachmentButton.Click += (s, e) => SaveAttachment();
        attachmentList.DoubleClick += (s, e) => OpenAttachment();
        attachmentPanel.Controls.Add(attachmentList);
        attachmentPanel.Controls.Add(saveAttachmentButton);
        attachmentPanel.Controls.Add(new Label { Text = "Вкладення (подвійний клік — відкрити):", Dock = DockStyle.Top, Height = 18 });

        previewBrowser.Navigating += OnPreviewNavigating;

        var previewPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        previewPanel.Controls.Add(previewBrowser);
        previewPanel.Controls.Add(attachmentPanel);
        previewPanel.Controls.Add(infoLabel);
        previewPanel.Controls.Add(subjectLabel);

        var rightSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        rightSplit.Panel1.Controls.Add(messageList);
        rightSplit.Panel2.Controls.Add(previewPanel);

        var mainSplit = new SplitContainer { Dock = DockStyle.Fill };
        mainSplit.Panel1.Controls.Add(folderTree);
        mainSplit.Panel2.Controls.Add(rightSplit);

        Controls.Add(mainSplit);
        Controls.Add(toolbar);
        Controls.Add(menu);
        Controls.Add(statusLabel);
        MainMenuStrip = menu;

        // Дерево заповнюємо, коли вікно вже створене, інакше вибір папки не спрацьовує
        Load += (s, e) =>
        {
            mainSplit.SplitterDistance = 230;
            rightSplit.SplitterDistance = 300;

            LoadFolderTree();
            if (folderTree.Nodes.Count == 0)
                statusLabel.Text = "Додайте обліковий запис: Файл → Новий обліковий запис";
        };
    }

    private void LoadFolderTree(int? folderToSelect = null)
    {
        folderToSelect ??= currentFolder?.Id;
        TreeNode nodeToSelect = null;

        folderTree.BeginUpdate();
        folderTree.Nodes.Clear();
        foreach (var account in accountService.GetAccounts())
        {
            var accountNode = new TreeNode(account.Email) { Tag = account };
            foreach (var folder in organizer.GetFolders(account.Id))
            {
                var folderNode = new TreeNode(FolderTitle(folder)) { Tag = folder };
                accountNode.Nodes.Add(folderNode);
                if (folder.Id == folderToSelect)
                    nodeToSelect = folderNode;
            }
            folderTree.Nodes.Add(accountNode);
            accountNode.Expand();
        }
        folderTree.EndUpdate();

        if (nodeToSelect == null && folderTree.Nodes.Count > 0 && folderTree.Nodes[0].Nodes.Count > 0)
            nodeToSelect = folderTree.Nodes[0].Nodes[0];

        folderTree.SelectedNode = nodeToSelect;
    }

    private void RefreshFolderCounters()
    {
        foreach (TreeNode accountNode in folderTree.Nodes)
        {
            var folders = organizer.GetFolders(((Account)accountNode.Tag).Id);
            foreach (TreeNode folderNode in accountNode.Nodes)
            {
                var updated = folders.FirstOrDefault(f => f.Id == ((Folder)folderNode.Tag).Id);
                if (updated != null)
                    folderNode.Text = FolderTitle(updated);
            }
        }
    }

    private static string FolderTitle(Folder folder) =>
        folder.UnreadCount > 0 ? $"{folder.Name} ({folder.UnreadCount})" : folder.Name;

    private void OnFolderSelected(object sender, TreeViewEventArgs e)
    {
        if (e.Node.Tag is Account && e.Node.Nodes.Count > 0)
        {
            folderTree.SelectedNode = e.Node.Nodes[0];
            return;
        }

        if (e.Node.Tag is Folder folder)
            LoadMessages(folder);
    }

    private void LoadMessages(Folder folder)
    {
        currentFolder = folder;

        var stopwatch = Stopwatch.StartNew();
        var messages = organizer.GetMessages(folder.Id);
        ShowMessageList(messages);
        stopwatch.Stop();

        statusLabel.Text = $"{folder.Name}: листів {messages.Count}, непрочитаних {messages.Count(m => !m.IsRead)}. " +
                           $"Список завантажено за {stopwatch.ElapsedMilliseconds} мс";
    }

    private void ShowMessageList(List<EmailMessage> messages)
    {
        messageList.BeginUpdate();
        messageList.Items.Clear();
        foreach (var message in messages)
        {
            var item = new ListViewItem("") { Tag = message };
            item.SubItems.Add(message.From);
            item.SubItems.Add(message.Subject == "" ? "(без теми)" : message.Subject);
            item.SubItems.Add(message.Date.ToString("dd.MM.yyyy HH:mm"));
            item.SubItems.Add(message.AttachmentCount > 0 ? message.AttachmentCount.ToString() : "");
            item.Font = message.IsRead ? messageList.Font : boldFont;
            messageList.Items.Add(item);
        }
        messageList.EndUpdate();
        ClearPreview();
    }

    private void ShowSelectedMessage()
    {
        var header = SelectedHeader;
        if (header == null)
        {
            ClearPreview();
            return;
        }

        currentMessage = organizer.GetMessage(header.Id);
        if (currentMessage == null)
            return;

        subjectLabel.Text = currentMessage.Subject == "" ? "(без теми)" : currentMessage.Subject;
        infoLabel.Text = $"Від: {currentMessage.From}\r\n" +
                         $"Кому: {string.Join(", ", currentMessage.To)}" +
                         (currentMessage.Cc.Count > 0 ? $"\r\nКопія: {string.Join(", ", currentMessage.Cc)}" : "") +
                         $"\r\nДата: {currentMessage.Date:dd.MM.yyyy HH:mm}";

        previewBrowser.DocumentText = BuildPreviewHtml(currentMessage);

        attachmentList.Items.Clear();
        foreach (var attachment in currentMessage.Attachments)
            attachmentList.Items.Add(attachment);
        attachmentPanel.Visible = currentMessage.Attachments.Count > 0;

        if (!header.IsRead)
        {
            organizer.SetRead(header.Id, true);
            header.IsRead = true;
            messageList.SelectedItems[0].Font = messageList.Font;
            RefreshFolderCounters();
        }
    }

    private static string BuildPreviewHtml(EmailMessage message)
    {
        string content;
        if (message.IsHtml)
            content = Regex.Replace(message.Body, "<meta[^>]*charset[^>]*>", "", RegexOptions.IgnoreCase);
        else
            content = "<pre style=\"white-space:pre-wrap;font-family:Segoe UI,Arial;font-size:10pt\">" +
                      WebUtility.HtmlEncode(message.Body) + "</pre>";

        return "<html><head><meta http-equiv=\"Content-Type\" content=\"text/html; charset=utf-8\"></head>" +
               "<body style=\"font-family:Segoe UI,Arial;font-size:10pt;background:#ffffff\">" +
               content + "</body></html>";
    }

    private void OnPreviewNavigating(object sender, WebBrowserNavigatingEventArgs e)
    {
        // Посилання з листа відкриваємо у звичайному браузері, а не всередині панелі перегляду
        if (e.Url.Scheme == "http" || e.Url.Scheme == "https" || e.Url.Scheme == "mailto")
        {
            e.Cancel = true;
            Process.Start(new ProcessStartInfo(e.Url.ToString()) { UseShellExecute = true });
        }
    }

    private void ClearPreview()
    {
        currentMessage = null;
        subjectLabel.Text = "";
        infoLabel.Text = "";
        previewBrowser.DocumentText = "<html><body style=\"background:#ffffff\"></body></html>";
        attachmentList.Items.Clear();
        attachmentPanel.Visible = false;
    }

    private string AskPassword(Account account)
    {
        var password = accountService.GetPassword(account.Id) ?? InputDialog.AskPassword(this, account.Email);
        if (password != null)
            accountService.RememberPassword(account.Id, password);
        return password;
    }

    private Account RequireAccount()
    {
        var account = CurrentAccount;
        if (account == null)
            MessageBox.Show(this, "Спочатку додайте обліковий запис (Файл → Новий обліковий запис).",
                "Немає облікового запису", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return account;
    }

    private void AddAccount()
    {
        using var form = new AccountForm(autoConfig);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var account = accountService.AddAccount(form.Account);
            if (form.Password != "")
                accountService.RememberPassword(account.Id, form.Password);

            var inbox = organizer.GetFolders(account.Id).First(f => f.Type == FolderType.Inbox);
            LoadFolderTree(inbox.Id);
            statusLabel.Text = $"Обліковий запис {account.Email} додано";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task FetchMail()
    {
        var account = RequireAccount();
        if (account == null)
            return;

        var password = AskPassword(account);
        if (password == null)
            return;

        fetchButton.Enabled = false;
        statusLabel.Text = $"Отримання пошти для {account.Email}...";
        try
        {
            int newCount = await receiveService.FetchAsync(account, password);
            LoadFolderTree();
            statusLabel.Text = newCount == 0 ? "Нових листів немає" : $"Отримано нових листів: {newCount}";
        }
        catch (Exception ex)
        {
            if (ex is MailReceiveException && ex.InnerException is MailKit.Security.AuthenticationException)
                accountService.ForgetPassword(account.Id);

            statusLabel.Text = "Помилка отримання пошти";
            MessageBox.Show(this, ex.Message, "Не вдалося отримати пошту", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            fetchButton.Enabled = true;
        }
    }

    private void Compose(EmailMessage initial = null)
    {
        var account = RequireAccount();
        if (account == null)
            return;

        using var form = new ComposeForm(bus, account, initial);
        form.ShowDialog(this);
        LoadFolderTree();
    }

    private void Reply()
    {
        var account = RequireAccount();
        if (account == null || currentMessage == null)
            return;

        var reply = EmailMessageBuilder.ReplyTo(currentMessage, account.Email).BuildDraft();
        Compose(reply);
    }

    private void OpenDraft()
    {
        if (currentFolder?.Type != FolderType.Drafts || SelectedHeader == null)
            return;

        Compose(organizer.GetMessage(SelectedHeader.Id));
    }

    private void SaveAttachment()
    {
        if (attachmentList.SelectedItem is not AttachmentInfo attachment)
        {
            if (attachmentList.Items.Count == 0)
                return;
            attachment = (AttachmentInfo)attachmentList.Items[0];
        }

        using var dialog = new FolderBrowserDialog { Description = "Куди зберегти вкладення?" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var path = attachmentService.SaveToDisk(attachment, dialog.SelectedPath);
            statusLabel.Text = "Збережено: " + path;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OpenAttachment()
    {
        if (attachmentList.SelectedItem is AttachmentInfo attachment && File.Exists(attachment.FilePath))
            Process.Start(new ProcessStartInfo(attachment.FilePath) { UseShellExecute = true });
    }
}
