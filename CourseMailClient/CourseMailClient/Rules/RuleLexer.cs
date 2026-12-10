namespace CourseMailClient.Rules;

public enum TokenType
{
    Word,
    String,
    LeftParen,
    RightParen,
    End
}

public record Token(TokenType Type, string Text, int Position);

public static class RuleLexer
{
    public static List<Token> Tokenize(string text)
    {
        var tokens = new List<Token>();
        int i = 0;

        while (i < text.Length)
        {
            char c = text[i];

            if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (c == '(')
            {
                tokens.Add(new Token(TokenType.LeftParen, "(", i));
                i++;
            }
            else if (c == ')')
            {
                tokens.Add(new Token(TokenType.RightParen, ")", i));
                i++;
            }
            else if (c == '"')
            {
                int end = text.IndexOf('"', i + 1);
                if (end < 0)
                    throw new RuleSyntaxException("Не закрито лапки", i);

                tokens.Add(new Token(TokenType.String, text.Substring(i + 1, end - i - 1), i));
                i = end + 1;
            }
            else
            {
                int start = i;
                while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] != '(' && text[i] != ')' && text[i] != '"')
                    i++;

                tokens.Add(new Token(TokenType.Word, text[start..i], start));
            }
        }

        tokens.Add(new Token(TokenType.End, "", text.Length));
        return tokens;
    }
}
