using System.Text.Json.Serialization;
using FreelanceDesk.Validation;

namespace FreelanceDesk.Models;

/// <summary>Базовий тип усіх збережуваних сутностей з унікальним ідентифікатором.</summary>
public abstract class Entity
{
    public Guid Id { get; init; } = Guid.NewGuid();
}

/// <summary>Спільні контактні реквізити клієнта й виконавця.</summary>
public abstract class Person : Entity
{
    private string _fullName = "";

    public string FullName
    {
        get => _fullName;
        set => _fullName = Guard.Required(value, "ПІБ");
    }

    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Notes { get; set; } = "";

    /// <summary>Ознака активного запису; архівні записи не пропонуються для вибору.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Роль особи у системі (визначається підкласом).</summary>
    [JsonIgnore]
    public abstract string RoleName { get; }

    /// <summary>Підпис для списків і карток.</summary>
    public virtual string DisplayName() => FullName;

    public override string ToString() => DisplayName();
}

/// <summary>Замовник проєктів: приватна особа або компанія.</summary>
public sealed class Client : Person
{
    public ClientKind Kind { get; set; } = ClientKind.Individual;
    public string CompanyName { get; set; } = "";

    [JsonIgnore]
    public override string RoleName => "Клієнт";

    public override string DisplayName() =>
        Kind == ClientKind.Company && CompanyName.Length > 0
            ? $"{CompanyName} ({FullName})"
            : FullName;
}

/// <summary>Виконавець (фрилансер), якому призначають завдання.</summary>
public sealed class Freelancer : Person
{
    private string _specialization = "";
    private decimal _hourlyRate;
    private int _maxActiveTasks = 5;

    public string Specialization
    {
        get => _specialization;
        set => _specialization = Guard.Required(value, "Спеціалізація");
    }

    /// <summary>Погодинна ставка, грн.</summary>
    public decimal HourlyRate
    {
        get => _hourlyRate;
        set => _hourlyRate = Guard.InRange(value, 0, InputRules.MaxHourlyRate, "Погодинна ставка");
    }

    /// <summary>Найбільша кількість одночасно активних завдань.</summary>
    public int MaxActiveTasks
    {
        get => _maxActiveTasks;
        set => _maxActiveTasks = Guard.InRange(value, 1, InputRules.MaxActiveTasksLimit, "Ліміт активних завдань");
    }

    public string Skills { get; set; } = "";

    [JsonIgnore]
    public override string RoleName => "Виконавець";

    public override string DisplayName() => $"{FullName} — {Specialization}";
}

/// <summary>Обліковий запис менеджера, який працює із системою.</summary>
public sealed class UserAccount : Entity
{
    public string Login { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string PasswordSalt { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
