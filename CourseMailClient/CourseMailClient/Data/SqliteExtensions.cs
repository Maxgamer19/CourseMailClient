using System.Globalization;
using Microsoft.Data.Sqlite;

namespace CourseMailClient.Data;

public static class SqliteExtensions
{
    private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

    public static SqliteCommand Command(this SqliteConnection connection, string sql, SqliteTransaction transaction = null)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        return command;
    }

    public static SqliteCommand With(this SqliteCommand command, string name, object value)
    {
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    public static int InsertAndGetId(this SqliteCommand command)
    {
        command.CommandText += "; SELECT last_insert_rowid();";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public static string ToDbDate(DateTime date) =>
        date.ToUniversalTime().ToString(DateFormat, CultureInfo.InvariantCulture);

    public static DateTime FromDbDate(string value)
    {
        var utc = DateTime.ParseExact(value, DateFormat, CultureInfo.InvariantCulture);
        return DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
    }

    public static string GetStringOrEmpty(this SqliteDataReader reader, string column)
    {
        var index = reader.GetOrdinal(column);
        return reader.IsDBNull(index) ? "" : reader.GetString(index);
    }

    public static int GetIntOrZero(this SqliteDataReader reader, string column)
    {
        var index = reader.GetOrdinal(column);
        return reader.IsDBNull(index) ? 0 : reader.GetInt32(index);
    }
}
