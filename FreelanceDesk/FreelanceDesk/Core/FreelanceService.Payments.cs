using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.Core;

/// <summary>Команди оплат: надходження від клієнтів і виплати виконавцям.</summary>
public sealed partial class FreelanceService
{
    /// <summary>Реєструє оплату клієнта в межах залишку бюджету проєкту.</summary>
    public Guid AddClientPayment(ClientPayment payment)
    {
        var copy = Copy(payment);
        Write(s =>
        {
            var project = Require(s.Projects, copy.ProjectId, "Проєкт");
            if (project.Status == ProjectStatus.Cancelled)
                throw new DomainException("Для скасованого проєкту оплату не приймають.");

            var remaining = FinanceCalculator.RemainingBudget(project, s.Payments);
            if (copy.Amount > remaining)
                throw new DomainException(
                    $"Сума {copy.Amount:N2} грн перевищує залишок бюджету проєкту ({remaining:N2} грн).");

            copy.ClientId = project.ClientId;
            copy.PaidAt = copy.Status == PaymentStatus.Paid ? Now : null;
            s.Payments.Add(copy);
        });
        return copy.Id;
    }

    /// <summary>Реєструє виплату виконавцю в межах нарахованої та ще не виплаченої суми.</summary>
    public Guid AddPayout(FreelancerPayout payout)
    {
        var copy = Copy(payout);
        Write(s =>
        {
            Require(s.Projects, copy.ProjectId, "Проєкт");
            var freelancer = Require(s.Freelancers, copy.FreelancerId, "Виконавця");

            if (!s.Tasks.Any(t => t.ProjectId == copy.ProjectId && t.FreelancerId == copy.FreelancerId))
                throw new DomainException($"Виконавець {freelancer.FullName} не має завдань у цьому проєкті.");

            if (copy.TaskId is { } taskId)
            {
                var task = Require(s.Tasks, taskId, "Завдання");
                if (task.FreelancerId != copy.FreelancerId || task.ProjectId != copy.ProjectId)
                    throw new DomainException("Обране завдання належить іншому виконавцю або проєкту.");
            }

            var owed = FinanceCalculator.OwedToFreelancer(freelancer, s.Tasks, s.Payments, copy.ProjectId);
            if (copy.Amount > owed)
                throw new DomainException(
                    $"Сума {copy.Amount:N2} грн перевищує заборгованість перед виконавцем ({owed:N2} грн). " +
                    "Нарахування виникає лише за виконані завдання.");

            copy.PaidAt = copy.Status == PaymentStatus.Paid ? Now : null;
            s.Payments.Add(copy);
        });
        return copy.Id;
    }

    /// <summary>Підтверджує надходження або проведення очікуваної оплати.</summary>
    public void MarkPaymentPaid(Guid paymentId)
    {
        Write(s =>
        {
            var payment = Require(s.Payments, paymentId, "Оплату");
            if (payment.Status != PaymentStatus.Pending)
                throw new DomainException($"Позначити оплаченою можна лише очікувану оплату (зараз: {payment.Status.Name()}).");
            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = Now;
        });
    }

    /// <summary>Скасовує очікувану оплату. Проведені оплати не скасовуються.</summary>
    public void CancelPayment(Guid paymentId, string reason)
    {
        Write(s =>
        {
            var payment = Require(s.Payments, paymentId, "Оплату");
            if (payment.Status != PaymentStatus.Pending)
                throw new DomainException("Скасувати можна лише очікувану оплату. Проведену оплату коригують новим записом.");
            payment.Status = PaymentStatus.Cancelled;
            if (!string.IsNullOrWhiteSpace(reason))
                payment.Comment = (payment.Comment + " Скасовано: " + reason.Trim()).Trim();
        });
    }
}
