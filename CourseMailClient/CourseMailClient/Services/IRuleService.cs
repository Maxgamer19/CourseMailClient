using CourseMailClient.Models;
using CourseMailClient.Rules;

namespace CourseMailClient.Services;

public interface IRuleService
{
    List<Rule> GetRules();
    Rule Parse(string text);
    Rule AddRule(string text);
    void DeleteRule(int ruleId);

    bool ApplyRules(EmailMessage message);
    int ApplyToAllMessages();
}
