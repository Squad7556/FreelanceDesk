using System.Text.Json.Serialization;
using FreelanceDesk.Validation;

namespace FreelanceDesk.Models;

/// <summary>Базовий клас оплати. Підтип визначає напрям руху коштів.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$kind")]
[JsonDerivedType(typeof(ClientPayment), "client")]
[JsonDerivedType(typeof(FreelancerPayout), "payout")]
public abstract class Payment : Entity
{
    private decimal _amount;

    public Guid ProjectId { get; set; }

    public decimal Amount
    {
        get => _amount;
        set => _amount = Guard.Positive(value, "Сума");
    }

    public DateTime Date { get; set; } = DateTime.Today;
    public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string Comment { get; set; } = "";
    public DateTime? PaidAt { get; set; }

    /// <summary>+1 для надходження, -1 для виплати.</summary>
    [JsonIgnore]
    public abstract int Direction { get; }

    [JsonIgnore]
    public abstract string KindName { get; }

    /// <summary>Ідентифікатор другої сторони оплати (клієнта або виконавця).</summary>
    [JsonIgnore]
    public abstract Guid CounterpartyId { get; }

    /// <summary>Сума зі знаком напряму для підсумків.</summary>
    [JsonIgnore]
    public decimal SignedAmount => Direction * Amount;

    /// <summary>Скасовані оплати не враховуються в розрахунках.</summary>
    [JsonIgnore]
    public bool Counts => Status != PaymentStatus.Cancelled;
}

/// <summary>Надходження коштів від клієнта за проєкт.</summary>
public sealed class ClientPayment : Payment
{
    public Guid ClientId { get; set; }
    public PaymentStage Stage { get; set; } = PaymentStage.Advance;

    public override int Direction => 1;
    public override string KindName => "Надходження від клієнта";
    public override Guid CounterpartyId => ClientId;
}

/// <summary>Виплата виконавцю за виконані завдання.</summary>
public sealed class FreelancerPayout : Payment
{
    public Guid FreelancerId { get; set; }
    public Guid? TaskId { get; set; }

    public override int Direction => -1;
    public override string KindName => "Виплата виконавцю";
    public override Guid CounterpartyId => FreelancerId;
}

/// <summary>Повний стан системи, що зберігається у файлі JSON.</summary>
public sealed class AppState
{
    public int Version { get; set; } = 1;
    public List<UserAccount> Accounts { get; set; } = [];
    public List<Client> Clients { get; set; } = [];
    public List<Freelancer> Freelancers { get; set; } = [];
    public List<Project> Projects { get; set; } = [];
    public List<ProjectTask> Tasks { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
}
