using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IAccountService
{
    List<Account> GetAccounts();
    Account GetAccount(int id);
    Account AddAccount(Account account);
}
