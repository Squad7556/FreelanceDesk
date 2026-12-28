using System.Text.Json.Serialization;
using FreelanceDesk.Validation;

namespace FreelanceDesk.Models;

/// <summary>Проєкт клієнта з бюджетом, строками та станом.</summary>
public sealed class Project : Entity
{
    private string _title = "";
    private decimal _budget;

    public string Title
    {
        get => _title;
        set => _title = Guard.Required(value, "Назва проєкту");
    }

    public string Description { get; set; } = "";
    public Guid ClientId { get; set; }

    /// <summary>Погоджений із клієнтом бюджет, грн.</summary>
    public decimal Budget
    {
        get => _budget;
        set => _budget = Guard.Positive(value, "Бюджет");
    }

    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime Deadline { get; set; } = DateTime.Today.AddDays(30);
    public ProjectStatus Status { get; set; } = ProjectStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? ClosedAt { get; set; }
    public string CloseReason { get; set; } = "";

    /// <summary>Проєкт ще не закрито: у ньому можна змінювати завдання.</summary>
    [JsonIgnore]
    public bool IsOpen => Status is ProjectStatus.Draft or ProjectStatus.Active or ProjectStatus.OnHold;

    public bool IsOverdue(DateTime today) => IsOpen && Deadline.Date < today.Date;

    public int DaysLeft(DateTime today) => (Deadline.Date - today.Date).Days;
}

/// <summary>Завдання проєкту, яке виконує призначений виконавець.</summary>
public sealed class ProjectTask : Entity
{
    private string _title = "";
    private decimal _estimateHours = 1;
    private decimal _loggedHours;

    public Guid ProjectId { get; set; }
    public Guid? FreelancerId { get; set; }

    public string Title
    {
        get => _title;
        set => _title = Guard.Required(value, "Назва завдання");
    }

    public string Description { get; set; } = "";
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;
    public WorkStatus Status { get; set; } = WorkStatus.New;

    /// <summary>Оцінка трудомісткості, год.</summary>
    public decimal EstimateHours
    {
        get => _estimateHours;
        set => _estimateHours = Guard.InRange(value, InputRules.MinEstimateHours, InputRules.MaxEstimateHours, "Оцінка, год");
    }

    /// <summary>Фактично витрачений час, год.</summary>
    public decimal LoggedHours
    {
        get => _loggedHours;
        set => _loggedHours = Guard.NonNegative(value, "Витрачено, год");
    }

    public DateTime Deadline { get; set; } = DateTime.Today.AddDays(7);
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }

    /// <summary>Завдання ще потребує роботи (нове, у роботі або на перевірці).</summary>
    [JsonIgnore]
    public bool IsActiveWork => Status is WorkStatus.New or WorkStatus.InProgress or WorkStatus.Review;

    /// <summary>Залишок оцінених годин.</summary>
    [JsonIgnore]
    public decimal RemainingHours => Math.Max(0, EstimateHours - LoggedHours);

    public bool IsOverdue(DateTime today) => IsActiveWork && Deadline.Date < today.Date;
}
