using CourseMailClient.Core;
using CourseMailClient.Models;
using CourseMailClient.Services;

namespace CourseMailClient.UI;

public class MainForm : Form
{
    private readonly IAccountService accountService;
    private readonly IAutoConfigService autoConfig;
    private readonly IMessageOrganizerService organizer;

    private readonly TreeView folderTree = new() { Dock = DockStyle.Fill, HideSelection = false };
    private readonly ListView messageList = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false
    };
    private readonly ToolStripStatusLabel statusLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };

    private Folder currentFolder;

    public MainForm(ServiceBus bus)
    {
        accountService = bus.Resolve<IAccountService>();
        autoConfig = bus.Resolve<IAutoConfigService>();
        organizer = bus.Resolve<IMessageOrganizerService>();

        Text = "CourseMailClient — поштовий клієнт";
        Size = new Size(1200, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);

        BuildLayout();
        LoadFolderTree();

        if (folderTree.Nodes.Count == 0)
            statusLabel.Text = "Додайте обліковий запис: Файл → Новий обліковий запис";
    }

    private void BuildLayout()
    {
        var menu = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("Файл");
        fileMenu.DropDownItems.Add("Новий обліковий запис...", null, (s, e) => AddAccount());
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("Вихід", null, (s, e) => Close());
        menu.Items.Add(fileMenu);

        messageList.Columns.Add("!", 28);
        messageList.Columns.Add("Від", 240);
        messageList.Columns.Add("Тема", 380);
        messageList.Columns.Add("Дата", 120);

        folderTree.AfterSelect += OnFolderSelected;

        var mainSplit = new SplitContainer { Dock = DockStyle.Fill };
        mainSplit.Panel1.Controls.Add(folderTree);
        mainSplit.Panel2.Controls.Add(messageList);

        var status = new StatusStrip();
        status.Items.Add(statusLabel);

        Controls.Add(mainSplit);
        Controls.Add(menu);
        Controls.Add(status);
        MainMenuStrip = menu;

        Load += (s, e) => mainSplit.SplitterDistance = 230;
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
                var folderNode = new TreeNode(folder.Name) { Tag = folder };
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

    private void OnFolderSelected(object sender, TreeViewEventArgs e)
    {
        if (e.Node.Tag is Account && e.Node.Nodes.Count > 0)
        {
            folderTree.SelectedNode = e.Node.Nodes[0];
            return;
        }

        if (e.Node.Tag is Folder folder)
        {
            currentFolder = folder;
            statusLabel.Text = folder.Name;
        }
    }

    private void AddAccount()
    {
        using var form = new AccountForm(autoConfig);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var account = accountService.AddAccount(form.Account);
            var inbox = organizer.GetFolders(account.Id).First(f => f.Type == FolderType.Inbox);
            LoadFolderTree(inbox.Id);
            statusLabel.Text = $"Обліковий запис {account.Email} додано";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
