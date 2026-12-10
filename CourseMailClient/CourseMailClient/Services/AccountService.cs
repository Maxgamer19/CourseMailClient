using CourseMailClient.Data;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class AccountService : IAccountService
{
    private readonly DatabaseManager db;
    private readonly AccountRepository accounts;
    private readonly FolderRepository folders;
    private readonly Dictionary<int, string> sessionPasswords = new();

    public AccountService(DatabaseManager db, AccountRepository accounts, FolderRepository folders)
    {
        this.db = db;
        this.accounts = accounts;
        this.folders = folders;
    }

    public List<Account> GetAccounts() => accounts.GetAll();

    public Account GetAccount(int id) => accounts.GetById(id);

    public Account AddAccount(Account account)
    {
        if (accounts.GetAll().Any(a => a.Email.Equals(account.Email, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Обліковий запис {account.Email} уже додано.");

        db.RunInTransaction((connection, transaction) =>
        {
            account.Id = accounts.Insert(account, connection, transaction);
            folders.CreateSystemFolders(account.Id, connection, transaction);
        });
        return account;
    }

    public void RememberPassword(int accountId, string password) => sessionPasswords[accountId] = password;

    public string GetPassword(int accountId) =>
        sessionPasswords.TryGetValue(accountId, out var password) ? password : null;

    public void ForgetPassword(int accountId) => sessionPasswords.Remove(accountId);
}
