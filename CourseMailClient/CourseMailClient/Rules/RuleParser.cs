using CourseMailClient.Models;

namespace CourseMailClient.Rules;

// Граматика:
//   rule      := IF condition THEN action
//   condition := and (OR and)*
//   and       := not (AND not)*
//   not       := NOT not | primary
//   primary   := ( condition ) | HasAttachment | field operator "text"
//   action    := MOVE TO "folder" | SET CATEGORY "name" | SET IMPORTANCE HIGH|NORMAL|LOW
public class RuleParser
{
    private List<Token> tokens;
    private int position;

    private Token Current => tokens[position];

    public Rule Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new RuleSyntaxException("Правило порожнє", 0);

        tokens = RuleLexer.Tokenize(text);
        position = 0;

        ExpectWord("IF");
        var condition = ParseOr();
        ExpectWord("THEN");
        var action = ParseAction();

        if (Current.Type != TokenType.End)
            throw Error($"Зайвий текст після дії: «{Current.Text}»");

        return new Rule { Text = text.Trim(), Condition = condition, Action = action };
    }

    private IExpression ParseOr()
    {
        var left = ParseAnd();
        while (IsWord("OR"))
        {
            Next();
            left = new OrExpression(left, ParseAnd());
        }
        return left;
    }

    private IExpression ParseAnd()
    {
        var left = ParseNot();
        while (IsWord("AND"))
        {
            Next();
            left = new AndExpression(left, ParseNot());
        }
        return left;
    }

    private IExpression ParseNot()
    {
        if (IsWord("NOT"))
        {
            Next();
            return new NotExpression(ParseNot());
        }
        return ParsePrimary();
    }

    private IExpression ParsePrimary()
    {
        if (Current.Type == TokenType.LeftParen)
        {
            Next();
            var inner = ParseOr();
            if (Current.Type != TokenType.RightParen)
                throw Error("Очікувалась закриваюча дужка «)»");
            Next();
            return inner;
        }

        if (IsWord("HASATTACHMENT"))
        {
            Next();
            return new HasAttachmentExpression();
        }

        var field = ParseField();
        var op = ParseOperator();
        var value = ExpectString();
        return new ConditionExpression(field, op, value);
    }

    private MessageField ParseField()
    {
        if (Current.Type != TokenType.Word)
            throw Error("Очікувалось поле листа (From, Subject, Body або HasAttachment)");

        MessageField field = Current.Text.ToUpperInvariant() switch
        {
            "FROM" => MessageField.From,
            "SUBJECT" => MessageField.Subject,
            "BODY" => MessageField.Body,
            _ => throw Error($"Невідоме поле «{Current.Text}»")
        };
        Next();
        return field;
    }

    private CompareOperator ParseOperator()
    {
        if (IsWord("CONTAINS"))
        {
            Next();
            return CompareOperator.Contains;
        }
        if (IsWord("EQUALS"))
        {
            Next();
            return CompareOperator.Equals;
        }
        if (IsWord("STARTS"))
        {
            Next();
            ExpectWord("WITH");
            return CompareOperator.StartsWith;
        }
        throw Error($"Невідомий оператор «{Current.Text}», очікувалось CONTAINS, EQUALS або STARTS WITH");
    }

    private IRuleAction ParseAction()
    {
        if (IsWord("MOVE"))
        {
            Next();
            ExpectWord("TO");
            return new MoveToFolderAction(ExpectString());
        }

        if (IsWord("SET"))
        {
            Next();
            if (IsWord("CATEGORY"))
            {
                Next();
                return new SetCategoryAction(ExpectString());
            }
            if (IsWord("IMPORTANCE"))
            {
                Next();
                return new SetImportanceAction(ParseImportance());
            }
            throw Error("Після SET очікувалось CATEGORY або IMPORTANCE");
        }

        throw Error("Невідома дія, очікувалось MOVE TO або SET");
    }

    private Importance ParseImportance()
    {
        Importance importance = Current.Text.ToUpperInvariant() switch
        {
            "HIGH" => Importance.High,
            "NORMAL" => Importance.Normal,
            "LOW" => Importance.Low,
            _ => throw Error("Важливість має бути HIGH, NORMAL або LOW")
        };
        Next();
        return importance;
    }

    private bool IsWord(string keyword)
    {
        return Current.Type == TokenType.Word &&
               Current.Text.Equals(keyword, StringComparison.OrdinalIgnoreCase);
    }

    private void ExpectWord(string keyword)
    {
        if (!IsWord(keyword))
            throw Error($"Очікувалось ключове слово {keyword}");
        Next();
    }

    private string ExpectString()
    {
        if (Current.Type != TokenType.String)
            throw Error("Очікувався текст у лапках");

        var value = Current.Text;
        Next();
        return value;
    }

    private void Next()
    {
        if (position < tokens.Count - 1)
            position++;
    }

    private RuleSyntaxException Error(string message) => new(message, Current.Position);
}
