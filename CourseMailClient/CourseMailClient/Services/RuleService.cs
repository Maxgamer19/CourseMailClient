using CourseMailClient.Data;
using CourseMailClient.Models;
using CourseMailClient.Rules;

namespace CourseMailClient.Services;

public class RuleService : IRuleService
{
    private readonly RuleRepository ruleRepository;
    private readonly MessageRepository messages;
    private readonly FolderRepository folders;
    private readonly RuleParser parser = new();

    public RuleService(RuleRepository ruleRepository, MessageRepository messages, FolderRepository folders)
    {
        this.ruleRepository = ruleRepository;
        this.messages = messages;
        this.folders = folders;
    }

    public List<Rule> GetRules()
    {
        var result = new List<Rule>();
        foreach (var record in ruleRepository.GetAll().Where(r => r.IsEnabled))
        {
            var rule = parser.Parse(record.Text);
            rule.Id = record.Id;
            result.Add(rule);
        }
        return result;
    }

    public Rule Parse(string text) => parser.Parse(text);

    public Rule AddRule(string text)
    {
        var rule = parser.Parse(text);
        rule.Id = ruleRepository.Insert(rule.Text);
        return rule;
    }

    public void DeleteRule(int ruleId) => ruleRepository.Delete(ruleId);

    public bool ApplyRules(EmailMessage message)
    {
        return ApplyRules(message, GetRules());
    }

    public int ApplyToAllMessages()
    {
        var rules = GetRules();
        int changedCount = 0;

        foreach (var message in messages.GetForRules())
        {
            if (ApplyRules(message, rules))
            {
                messages.UpdateOrganization(message);
                changedCount++;
            }
        }
        return changedCount;
    }

    private bool ApplyRules(EmailMessage message, List<Rule> rules)
    {
        bool changed = false;
        foreach (var rule in rules)
        {
            if (rule.ApplyTo(message, folders))
                changed = true;
        }
        return changed;
    }
}
