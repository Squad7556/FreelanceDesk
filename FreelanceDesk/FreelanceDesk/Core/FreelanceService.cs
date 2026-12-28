using System.Text.Json;
using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.Core;

/// <summary>
/// Єдина точка входу для запитів і команд. Тематичні частини partial-класу
/// розміщено у файлах FreelanceService.*.cs.
/// </summary>
public sealed partial class FreelanceService
{
    private readonly IDataRepository _repository;
    private readonly Func<DateTime> _clock;
    private readonly object _sync = new();
    private AppState _state;

    /// <summary>Подія після кожної успішно збереженої зміни.</summary>
    public event EventHandler? DataChanged;

    public FreelanceService(IDataRepository repository, Func<DateTime>? clock = null)
    {
        _repository = repository;
        _clock = clock ?? (() => DateTime.Now);
        _state = repository.Load();
    }

    public string DataLocation => _repository.Location;
    public bool RecoveredFromBackup => _repository.RecoveredFromBackup;
    public DateTime Now => _clock();
    public DateTime Today => _clock().Date;

    /// <summary>
    /// Виконує команду над копією стану. Якщо зміна порушує правило або не
    /// зберігається, робочий стан лишається попереднім.
    /// </summary>
    private void Write(Action<AppState> change)
    {
        lock (_sync)
        {
            var draft = Copy(_state);
            change(draft);
            DataValidator.EnsureValid(draft);
            _repository.Save(draft);
            _state = draft;
        }
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Виконує запит до поточного стану під блокуванням.</summary>
    private T Read<T>(Func<AppState, T> query)
    {
        lock (_sync)
            return query(_state);
    }

    /// <summary>Глибока копія об’єкта через серіалізацію JSON.</summary>
    public static T Copy<T>(T value) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, JsonDataRepository.Options), JsonDataRepository.Options)!;

    /// <summary>Знаходить сутність за ідентифікатором або повідомляє про її відсутність.</summary>
    private static T Require<T>(IEnumerable<T> items, Guid id, string what) where T : Entity =>
        items.FirstOrDefault(x => x.Id == id) ?? throw new DomainException($"{what} не знайдено. Оновіть список і спробуйте ще раз.");

    // ---------- Автентифікація ----------

    public SessionUser? Authenticate(string login, string password) =>
        Read(s => AuthService.Authenticate(s.Accounts, login, password));

    public void ChangePassword(Guid accountId, string current, string newPassword, string repeat)
    {
        if (newPassword.Length < InputRules.MinPasswordLength)
            throw new DomainException($"Новий пароль має містити щонайменше {InputRules.MinPasswordLength} символів.");
        if (newPassword != repeat)
            throw new DomainException("Новий пароль і підтвердження не збігаються.");

        Write(s =>
        {
            var account = Require(s.Accounts, accountId, "Обліковий запис");
            if (!PasswordSecurity.Verify(current, account.PasswordHash, account.PasswordSalt))
                throw new DomainException("Поточний пароль введено неправильно.");
            (account.PasswordHash, account.PasswordSalt) = PasswordSecurity.Create(newPassword);
        });
    }
}
