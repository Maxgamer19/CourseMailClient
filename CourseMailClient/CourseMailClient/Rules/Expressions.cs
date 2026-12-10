using CourseMailClient.Models;

namespace CourseMailClient.Rules;

public interface IExpression
{
    bool Interpret(EmailMessage message);
}

public enum MessageField
{
    From,
    Subject,
    Body
}

public enum CompareOperator
{
    Contains,
    Equals,
    StartsWith
}

public class ConditionExpression : IExpression
{
    public MessageField Field { get; }
    public CompareOperator Operator { get; }
    public string Value { get; }

    public ConditionExpression(MessageField field, CompareOperator op, string value)
    {
        Field = field;
        Operator = op;
        Value = value;
    }

    public bool Interpret(EmailMessage message)
    {
        var text = Field switch
        {
            MessageField.From => message.From,
            MessageField.Subject => message.Subject,
            _ => message.Body
        } ?? "";

        return Operator switch
        {
            CompareOperator.Contains => text.Contains(Value, StringComparison.OrdinalIgnoreCase),
            CompareOperator.Equals => text.Equals(Value, StringComparison.OrdinalIgnoreCase),
            _ => text.StartsWith(Value, StringComparison.OrdinalIgnoreCase)
        };
    }
}

public class HasAttachmentExpression : IExpression
{
    public bool Interpret(EmailMessage message) => message.HasAttachments;
}

public class AndExpression : IExpression
{
    private readonly IExpression left;
    private readonly IExpression right;

    public AndExpression(IExpression left, IExpression right)
    {
        this.left = left;
        this.right = right;
    }

    public bool Interpret(EmailMessage message) => left.Interpret(message) && right.Interpret(message);
}

public class OrExpression : IExpression
{
    private readonly IExpression left;
    private readonly IExpression right;

    public OrExpression(IExpression left, IExpression right)
    {
        this.left = left;
        this.right = right;
    }

    public bool Interpret(EmailMessage message) => left.Interpret(message) || right.Interpret(message);
}

public class NotExpression : IExpression
{
    private readonly IExpression inner;

    public NotExpression(IExpression inner)
    {
        this.inner = inner;
    }

    public bool Interpret(EmailMessage message) => !inner.Interpret(message);
}
