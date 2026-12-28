using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using FreelanceDesk.Models;

namespace FreelanceDesk.Core;

/// <summary>Контракт сховища стану системи.</summary>
public interface IDataRepository
{
    /// <summary>Розташування даних для показу користувачу.</summary>
    string Location { get; }

    /// <summary>Ознака того, що під час останнього завантаження дані відновлено з резервної копії.</summary>
    bool RecoveredFromBackup { get; }

    AppState Load();
    void Save(AppState state);
}

/// <summary>Збереження стану у файлі JSON із тимчасовим файлом і резервною копією.</summary>
public sealed class JsonDataRepository : IDataRepository
{
    private readonly string _path;
    private readonly string _tempPath;
    private readonly string _backupPath;

    public static JsonSerializerOptions Options { get; } = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonDataRepository(string? directory = null)
    {
        directory ??= Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FreelanceDesk");
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "freelance.json");
        _tempPath = _path + ".tmp";
        _backupPath = _path + ".bak";
    }

    public string Location => _path;
    public bool RecoveredFromBackup { get; private set; }

    public AppState Load()
    {
        RecoveredFromBackup = false;
        if (!File.Exists(_path) && !File.Exists(_backupPath))
        {
            var demo = DemoData.Create(DateTime.Today);
            Save(demo);
            return demo;
        }

        Exception? mainError = null;
        if (File.Exists(_path))
        {
            try
            {
                return ReadValid(_path);
            }
            catch (Exception ex)
            {
                mainError = ex;
            }
        }

        if (File.Exists(_backupPath))
        {
            try
            {
                var restored = ReadValid(_backupPath);
                if (File.Exists(_path))
                    File.Copy(_path, _path + ".damaged", overwrite: true);
                File.Copy(_backupPath, _path, overwrite: true);
                RecoveredFromBackup = true;
                return restored;
            }
            catch (Exception backupError)
            {
                throw new InvalidDataException(
                    "Не вдалося прочитати ні основний файл даних, ні резервну копію.",
                    mainError ?? backupError);
            }
        }

        throw new InvalidDataException("Файл даних пошкоджено, а резервної копії немає.", mainError);
    }

    public void Save(AppState state)
    {
        DataValidator.EnsureValid(state);
        var json = JsonSerializer.Serialize(state, Options);
        File.WriteAllText(_tempPath, json);

        // Перевіряємо, що записаний файл читається, і лише потім замінюємо основний.
        ReadValid(_tempPath);

        if (File.Exists(_path))
            File.Replace(_tempPath, _path, _backupPath);
        else
            File.Move(_tempPath, _path);
    }

    private static AppState ReadValid(string path)
    {
        var json = File.ReadAllText(path);
        var state = JsonSerializer.Deserialize<AppState>(json, Options)
                    ?? throw new InvalidDataException("Файл даних порожній.");
        DataValidator.EnsureValid(state);
        return state;
    }
}
