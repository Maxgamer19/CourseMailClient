using CourseMailClient.Models;

namespace CourseMailClient.Rules;

public class Rule
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    public IExpression Condition { get; set; }
    public IRuleAction Action { get; set; }

    public bool ApplyTo(EmailMessage message, IFolderLookup folders)
    {
        return Condition.Interpret(message) && Action.Apply(message, folders);
    }

    public override string ToString() => Text;
}
