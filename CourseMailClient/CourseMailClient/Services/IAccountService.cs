using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IAccountService
{
    List<Account> GetAccounts();
    Account GetAccount(int id);
    Account AddAccount(Account account);

    // Пароль живе лише в пам'яті до закриття програми
    void RememberPassword(int accountId, string password);
    string GetPassword(int accountId);
    void ForgetPassword(int accountId);
}
