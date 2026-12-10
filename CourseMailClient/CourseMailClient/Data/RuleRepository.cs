namespace CourseMailClient.Data;

public class RuleRecord
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
}

public class RuleRepository
{
    private readonly DatabaseManager db;

    public RuleRepository(DatabaseManager db)
    {
        this.db = db;
    }

    public List<RuleRecord> GetAll()
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command("SELECT Id, Text, IsEnabled FROM Rules ORDER BY Id").ExecuteReader();

        var result = new List<RuleRecord>();
        while (reader.Read())
        {
            result.Add(new RuleRecord
            {
                Id = reader.GetInt32(0),
                Text = reader.GetString(1),
                IsEnabled = reader.GetInt32(2) == 1
            });
        }
        return result;
    }

    public int Insert(string text)
    {
        return db.RunInTransaction((connection, transaction) =>
            connection.Command("INSERT INTO Rules (Text) VALUES ($text)", transaction)
                .With("$text", text)
                .InsertAndGetId());
    }

    public void Delete(int id)
    {
        db.RunInTransaction((connection, transaction) =>
        {
            connection.Command("DELETE FROM Rules WHERE Id = $id", transaction)
                .With("$id", id)
                .ExecuteNonQuery();
        });
    }
}
