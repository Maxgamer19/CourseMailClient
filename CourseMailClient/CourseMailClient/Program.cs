using CourseMailClient.UI;

namespace CourseMailClient;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        Application.ThreadException += (sender, e) =>
            MessageBox.Show(e.Exception.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);

        var bus = CompositionRoot.Build();
        Application.Run(new MainForm(bus));
    }
}
