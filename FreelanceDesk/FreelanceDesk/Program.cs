using FreelanceDesk.Core;
using FreelanceDesk.UI;

namespace FreelanceDesk;

internal static class Program
{
    /// <summary>Точка входу застосунку FreelanceDesk.</summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        ApplicationErrors.Install();
        Run();
    }

    /// <summary>
    /// Завантажує дані, показує форму входу та головне вікно. Вихід з
    /// облікового запису повертає до форми входу без перезапуску програми.
    /// </summary>
    private static void Run()
    {
        FreelanceService service;
        try
        {
            service = new FreelanceService(new JsonDataRepository());
        }
        catch (Exception ex)
        {
            ApplicationErrors.Log(ex);
            Ui.Error(null, "Не вдалося завантажити дані застосунку." + Environment.NewLine + ex.Message);
            return;
        }

        if (service.RecoveredFromBackup)
            Ui.Warn(null, "Основний файл даних пошкоджено. Дані відновлено з резервної копії.");

        while (true)
        {
            using var login = new LoginForm(service);
            if (login.ShowDialog() != DialogResult.OK || login.AuthenticatedUser is null)
                return;

            using var main = new MainForm(service, login.AuthenticatedUser);
            Application.Run(main);
            if (!main.LoggedOut)
                return;
        }
    }
}
