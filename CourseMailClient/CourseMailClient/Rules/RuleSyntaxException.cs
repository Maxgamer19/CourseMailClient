namespace CourseMailClient.Rules;

public class RuleSyntaxException : Exception
{
    public int Position { get; }

    public RuleSyntaxException(string message, int position)
        : base($"{message} (позиція {position + 1})")
    {
        Position = position;
    }
}
