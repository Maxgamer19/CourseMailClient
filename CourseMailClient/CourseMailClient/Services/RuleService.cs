using CourseMailClient.Data;
using CourseMailClient.Rules;

namespace CourseMailClient.Services;

public class RuleService : IRuleService
{
    private readonly RuleRepository ruleRepository;
    private readonly RuleParser parser = new();

    public RuleService(RuleRepository ruleRepository)
    {
        this.ruleRepository = ruleRepository;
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
}
