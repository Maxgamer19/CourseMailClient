using CourseMailClient.Core;
using CourseMailClient.Models;
using CourseMailClient.Rules;
using CourseMailClient.Services;

namespace CourseMailClient.UI;

public class RulesForm : Form
{
    private readonly Account account;
    private readonly IRuleService ruleService;
    private readonly IMessageOrganizerService organizer;

    private readonly ListBox rulesList = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true };
    private readonly TextBox ruleBox = new() { Dock = DockStyle.Fill };

    private const string HelpText =
        "Формат: IF <умова> THEN <дія>\r\n" +
        "Поля: From, Subject, Body, HasAttachment.  Оператори: CONTAINS, EQUALS, STARTS WITH.  Зв'язки: AND, OR, NOT, дужки.\r\n" +
        "Дії: MOVE TO \"папка\",  SET CATEGORY \"назва\",  SET IMPORTANCE HIGH | NORMAL | LOW\r\n" +
        "Приклади:\r\n" +
        "   IF From CONTAINS \"shop\" THEN MOVE TO \"Покупки\"\r\n" +
        "   IF Subject STARTS WITH \"[КПІ]\" AND HasAttachment THEN SET IMPORTANCE HIGH";

    public RulesForm(ServiceBus bus, Account account)
    {
        this.account = account;
        ruleService = bus.Resolve<IRuleService>();
        organizer = bus.Resolve<IMessageOrganizerService>();

        Text = "Правила сортування";
        Size = new Size(760, 480);
        StartPosition = FormStartPosition.CenterParent;

        var help = new Label { Text = HelpText, Dock = DockStyle.Top, Height = 100, Padding = new Padding(8), ForeColor = Color.DimGray };

        var addButton = new Button { Text = "Додати", AutoSize = true };
        addButton.Click += OnAdd;
        var inputPanel = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, Height = 36, Padding = new Padding(8, 0, 8, 0) };
        inputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        inputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        inputPanel.Controls.Add(ruleBox, 0, 0);
        inputPanel.Controls.Add(addButton, 1, 0);

        var deleteButton = new Button { Text = "Видалити правило", AutoSize = true };
        var applyButton = new Button { Text = "Застосувати до всіх листів", AutoSize = true };
        var closeButton = new Button { Text = "Закрити", AutoSize = true, DialogResult = DialogResult.OK };
        deleteButton.Click += OnDelete;
        applyButton.Click += OnApplyToAll;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(4) };
        buttons.Controls.Add(closeButton);
        buttons.Controls.Add(applyButton);
        buttons.Controls.Add(deleteButton);

        var listPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        listPanel.Controls.Add(rulesList);

        Controls.Add(listPanel);
        Controls.Add(inputPanel);
        Controls.Add(help);
        Controls.Add(buttons);

        AcceptButton = addButton;
        LoadRules();
    }

    private void LoadRules()
    {
        rulesList.Items.Clear();
        foreach (var rule in ruleService.GetRules())
            rulesList.Items.Add(rule);
    }

    private void OnAdd(object sender, EventArgs e)
    {
        Rule rule;
        try
        {
            rule = ruleService.Parse(ruleBox.Text);
        }
        catch (RuleSyntaxException ex)
        {
            MessageBox.Show(this, ex.Message, "Помилка в правилі", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ruleBox.Focus();
            ruleBox.SelectionStart = Math.Min(ex.Position, ruleBox.Text.Length);
            return;
        }

        if (rule.Action is MoveToFolderAction move && !FolderExists(move.FolderName))
        {
            var answer = MessageBox.Show(this,
                $"Папки «{move.FolderName}» немає. Створити її?\r\nЯкщо ні — змініть назву папки в правилі.",
                "Папка не знайдена", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
                return;

            organizer.CreateFolder(account.Id, move.FolderName);
        }

        ruleService.AddRule(ruleBox.Text);
        ruleBox.Clear();
        LoadRules();
    }

    private bool FolderExists(string name)
    {
        return organizer.GetFolders(account.Id)
            .Any(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private void OnDelete(object sender, EventArgs e)
    {
        if (rulesList.SelectedItem is not Rule rule)
            return;

        ruleService.DeleteRule(rule.Id);
        LoadRules();
    }

    private void OnApplyToAll(object sender, EventArgs e)
    {
        int changed = ruleService.ApplyToAllMessages();
        MessageBox.Show(this, $"Правила застосовано. Змінено листів: {changed}.", "Сортування",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
