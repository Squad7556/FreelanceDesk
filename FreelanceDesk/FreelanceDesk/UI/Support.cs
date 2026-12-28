using System.Text;

namespace FreelanceDesk.UI;

/// <summary>Відстежує зміни полів форми, щоб попередити про незбережене введення.</summary>
public sealed class FormChanges
{
    private bool _suspended;

    public bool IsDirty { get; private set; }

    public void Track(Control control)
    {
        switch (control)
        {
            case TextBox t: t.TextChanged += Changed; break;
            case ComboBox c: c.SelectedIndexChanged += Changed; c.TextChanged += Changed; break;
            case NumericUpDown n: n.ValueChanged += Changed; break;
            case DateTimePicker d: d.ValueChanged += Changed; break;
            case CheckBox b: b.CheckedChanged += Changed; break;
        }
    }

    /// <summary>Виконує завантаження значень без позначення форми зміненою.</summary>
    public void Load(Action fill)
    {
        _suspended = true;
        try { fill(); }
        finally { _suspended = false; }
        IsDirty = false;
    }

    public void Accept() => IsDirty = false;

    private void Changed(object? sender, EventArgs e)
    {
        if (!_suspended) IsDirty = true;
    }
}

/// <summary>Журнал непередбачених помилок у локальній папці застосунку.</summary>
public static class ApplicationErrors
{
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FreelanceDesk", "errors.log");

    public static void Install()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Ui.HandleError(null, e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) Log(ex);
        };
    }

    public static void Log(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Журнал не повинен заважати роботі застосунку.
        }
    }
}

/// <summary>Експорт видимих стовпців таблиці у CSV (UTF-8 з BOM, роздільник «;»).</summary>
public static class CsvExport
{
    public static void Export(DataGridView grid, string path)
    {
        var columns = grid.Columns.Cast<DataGridViewColumn>()
            .Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", columns.Select(c => Escape(c.HeaderText))));
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;
            sb.AppendLine(string.Join(";", columns.Select(c => Escape(row.Cells[c.Index].FormattedValue?.ToString() ?? ""))));
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    /// <summary>Пропонує ім’я файла та зберігає таблицю.</summary>
    public static void ExportWithDialog(IWin32Window owner, DataGridView grid, string defaultName)
    {
        if (grid.Rows.Count == 0)
        {
            Ui.Info(owner, "У таблиці немає рядків для експорту.");
            return;
        }
        using var dialog = new SaveFileDialog
        {
            Filter = "CSV (роздільник «;»)|*.csv", FileName = $"{defaultName}_{DateTime.Now:yyyyMMdd}.csv"
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        if (Ui.Try(owner, () => Export(grid, dialog.FileName)))
            Ui.Info(owner, $"Таблицю збережено у файл:{Environment.NewLine}{dialog.FileName}");
    }

    private static string Escape(string value) =>
        value.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
}
