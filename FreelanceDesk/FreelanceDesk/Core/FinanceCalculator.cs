using FreelanceDesk.Models;

namespace FreelanceDesk.Core;

/// <summary>Фінансовий стан проєкту.</summary>
public sealed record ProjectFinance(
    decimal Budget,
    decimal Received,
    decimal PendingIncoming,
    decimal LaborCost,
    decimal PaidOut,
    decimal FreelancerDebt,
    decimal ClientDebt,
    decimal Margin,
    decimal ProgressPercent);

/// <summary>Розрахунки з виконавцем і його завантаженість.</summary>
public sealed record FreelancerBalance(
    Freelancer Freelancer,
    int ActiveTasks,
    int DoneTasks,
    decimal LoggedHours,
    decimal RemainingHours,
    decimal Earned,
    decimal Paid,
    decimal Owed);

/// <summary>Обчислення вартості робіт, надходжень і заборгованостей.</summary>
public static class FinanceCalculator
{
    /// <summary>Вартість завдання: витрачені години × ставка виконавця.</summary>
    public static decimal TaskCost(ProjectTask task, Freelancer? freelancer) =>
        freelancer is null ? 0 : Math.Round(task.LoggedHours * freelancer.HourlyRate, 2);

    /// <summary>Нараховано виконавцю за виконані завдання (у межах проєкту або загалом).</summary>
    public static decimal Earned(Freelancer freelancer, IEnumerable<ProjectTask> tasks, Guid? projectId = null) =>
        tasks.Where(t => t.FreelancerId == freelancer.Id && t.Status == WorkStatus.Done &&
                         (projectId is null || t.ProjectId == projectId))
             .Sum(t => TaskCost(t, freelancer));

    /// <summary>Сума виплат виконавцю, що не скасовані (оплачені та очікувані).</summary>
    public static decimal PayoutsTotal(Guid freelancerId, IEnumerable<Payment> payments, Guid? projectId = null, Guid? excludePaymentId = null) =>
        payments.OfType<FreelancerPayout>()
                .Where(p => p.FreelancerId == freelancerId && p.Counts && p.Id != excludePaymentId &&
                            (projectId is null || p.ProjectId == projectId))
                .Sum(p => p.Amount);

    /// <summary>Скільки ще можна виплатити виконавцю за проєкт.</summary>
    public static decimal OwedToFreelancer(Freelancer freelancer, IEnumerable<ProjectTask> tasks,
        IEnumerable<Payment> payments, Guid projectId, Guid? excludePaymentId = null) =>
        Math.Max(0, Earned(freelancer, tasks, projectId) - PayoutsTotal(freelancer.Id, payments, projectId, excludePaymentId));

    /// <summary>Скільки клієнт ще може оплатити в межах бюджету.</summary>
    public static decimal RemainingBudget(Project project, IEnumerable<Payment> payments, Guid? excludePaymentId = null) =>
        project.Budget - payments.OfType<ClientPayment>()
            .Where(p => p.ProjectId == project.Id && p.Counts && p.Id != excludePaymentId)
            .Sum(p => p.Amount);

    /// <summary>Прогрес проєкту як частка оцінених годин виконаних завдань.</summary>
    public static decimal Progress(IEnumerable<ProjectTask> projectTasks)
    {
        var relevant = projectTasks.Where(t => t.Status != WorkStatus.Cancelled).ToList();
        var total = relevant.Sum(t => t.EstimateHours);
        if (total == 0) return 0;
        var done = relevant.Where(t => t.Status == WorkStatus.Done).Sum(t => t.EstimateHours);
        return Math.Round(done / total * 100, 1);
    }

    public static ProjectFinance ForProject(Project project, IEnumerable<ProjectTask> allTasks,
        IEnumerable<Payment> allPayments, IEnumerable<Freelancer> freelancers)
    {
        var tasks = allTasks.Where(t => t.ProjectId == project.Id).ToList();
        var payments = allPayments.Where(p => p.ProjectId == project.Id).ToList();
        var byId = freelancers.ToDictionary(f => f.Id);
        Freelancer? Of(ProjectTask t) => t.FreelancerId is { } id && byId.TryGetValue(id, out var f) ? f : null;

        var clientPayments = payments.OfType<ClientPayment>().ToList();
        var received = clientPayments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount);
        var pending = clientPayments.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount);

        var laborCost = tasks.Where(t => t.Status != WorkStatus.Cancelled).Sum(t => TaskCost(t, Of(t)));
        var paidOut = payments.OfType<FreelancerPayout>().Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount);
        var earned = tasks.Where(t => t.Status == WorkStatus.Done).Sum(t => TaskCost(t, Of(t)));

        return new ProjectFinance(
            Budget: project.Budget,
            Received: received,
            PendingIncoming: pending,
            LaborCost: laborCost,
            PaidOut: paidOut,
            FreelancerDebt: Math.Max(0, earned - paidOut),
            ClientDebt: Math.Max(0, project.Budget - received),
            Margin: project.Budget - laborCost,
            ProgressPercent: Progress(tasks));
    }

    public static FreelancerBalance ForFreelancer(Freelancer freelancer, IEnumerable<ProjectTask> allTasks, IEnumerable<Payment> payments)
    {
        var tasks = allTasks.Where(t => t.FreelancerId == freelancer.Id).ToList();
        var earned = Earned(freelancer, tasks);
        var paid = payments.OfType<FreelancerPayout>()
            .Where(p => p.FreelancerId == freelancer.Id && p.Status == PaymentStatus.Paid)
            .Sum(p => p.Amount);

        return new FreelancerBalance(
            freelancer,
            ActiveTasks: tasks.Count(t => t.IsActiveWork),
            DoneTasks: tasks.Count(t => t.Status == WorkStatus.Done),
            LoggedHours: tasks.Sum(t => t.LoggedHours),
            RemainingHours: tasks.Where(t => t.IsActiveWork).Sum(t => t.RemainingHours),
            Earned: earned,
            Paid: paid,
            Owed: Math.Max(0, earned - paid));
    }
}
