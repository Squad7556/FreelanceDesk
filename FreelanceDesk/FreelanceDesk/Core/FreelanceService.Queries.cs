using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.Core;

/// <summary>Запити для сторінок, карток і звітів. Повертають копії або рядки таблиць.</summary>
public sealed partial class FreelanceService
{
    // ---------- Окремі записи ----------

    public Client GetClient(Guid id) => Read(s => Copy(Require(s.Clients, id, "Клієнта")));
    public Freelancer GetFreelancer(Guid id) => Read(s => Copy(Require(s.Freelancers, id, "Виконавця")));
    public Project GetProject(Guid id) => Read(s => Copy(Require(s.Projects, id, "Проєкт")));
    public ProjectTask GetTask(Guid id) => Read(s => Copy(Require(s.Tasks, id, "Завдання")));
    public Payment GetPayment(Guid id) => Read(s => Copy(Require(s.Payments, id, "Оплату")));

    public List<Client> Clients(bool includeArchived = false) =>
        Read(s => s.Clients.Where(c => includeArchived || c.IsActive).OrderBy(c => c.DisplayName()).Select(Copy).ToList());

    public List<Freelancer> Freelancers(bool includeArchived = false) =>
        Read(s => s.Freelancers.Where(f => includeArchived || f.IsActive).OrderBy(f => f.FullName).Select(Copy).ToList());

    public List<Project> Projects(bool openOnly = false) =>
        Read(s => s.Projects.Where(p => !openOnly || p.IsOpen).OrderBy(p => p.Title).Select(Copy).ToList());

    public List<ProjectTask> Tasks(Guid? projectId = null) =>
        Read(s => s.Tasks.Where(t => projectId is null || t.ProjectId == projectId).Select(Copy).ToList());

    public string ClientName(Guid id) => Read(s => s.Clients.FirstOrDefault(c => c.Id == id)?.DisplayName() ?? "—");
    public string FreelancerName(Guid? id) => Read(s => s.Freelancers.FirstOrDefault(f => f.Id == id)?.FullName ?? "— не призначено —");
    public string ProjectTitle(Guid id) => Read(s => s.Projects.FirstOrDefault(p => p.Id == id)?.Title ?? "—");

    // ---------- Підказки для форм ----------

    public AssignmentCheck CheckAssignment(Guid freelancerId, Guid? excludeTaskId) =>
        Read(s => WorkloadRules.CheckAssignment(Require(s.Freelancers, freelancerId, "Виконавця"), s.Tasks, excludeTaskId));

    public Freelancer? SuggestFreelancer(string? specialization, Guid? excludeTaskId) =>
        Read(s => WorkloadRules.SuggestFreelancer(s.Freelancers, s.Tasks, specialization, excludeTaskId) is { } f ? Copy(f) : null);

    public decimal RemainingBudget(Guid projectId) =>
        Read(s => FinanceCalculator.RemainingBudget(Require(s.Projects, projectId, "Проєкт"), s.Payments));

    public decimal OwedToFreelancer(Guid freelancerId, Guid projectId) =>
        Read(s => FinanceCalculator.OwedToFreelancer(Require(s.Freelancers, freelancerId, "Виконавця"), s.Tasks, s.Payments, projectId));

    /// <summary>Виконавці, які мають завдання в проєкті (для виплат).</summary>
    public List<Freelancer> ProjectFreelancers(Guid projectId) =>
        Read(s => s.Freelancers.Where(f => s.Tasks.Any(t => t.ProjectId == projectId && t.FreelancerId == f.Id))
                               .OrderBy(f => f.FullName).Select(Copy).ToList());

    public ProjectFinance ProjectFinance(Guid projectId) =>
        Read(s => FinanceCalculator.ForProject(Require(s.Projects, projectId, "Проєкт"), s.Tasks, s.Payments, s.Freelancers));

    // ---------- Рядки таблиць ----------

    public List<ProjectRow> ProjectRows(string search, ProjectStatus? status) => Read(s =>
    {
        var text = search.Trim();
        return s.Projects
            .Where(p => status is null || p.Status == status)
            .Select(p => new { p, client = s.Clients.First(c => c.Id == p.ClientId) })
            .Where(x => text.Length == 0 ||
                        x.p.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                        x.client.DisplayName().Contains(text, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(x => x.p.Status is ProjectStatus.Completed or ProjectStatus.Cancelled)
            .ThenBy(x => x.p.Deadline)
            .Select(x =>
            {
                var tasks = s.Tasks.Where(t => t.ProjectId == x.p.Id).ToList();
                var fin = FinanceCalculator.ForProject(x.p, tasks, s.Payments, s.Freelancers);
                var countable = tasks.Count(t => t.Status != WorkStatus.Cancelled);
                return new ProjectRow(x.p.Id, x.p.Title, x.client.DisplayName(), x.p.Status.Name(),
                    x.p.StartDate, x.p.Deadline, x.p.Budget, fin.Received, fin.ProgressPercent,
                    $"{tasks.Count(t => t.Status == WorkStatus.Done)} з {countable}");
            }).ToList();
    });

    public List<TaskRow> TaskRows(Guid projectId) => Read(s =>
        s.Tasks.Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.Status).ThenBy(t => t.Deadline)
            .Select(t =>
            {
                var f = s.Freelancers.FirstOrDefault(x => x.Id == t.FreelancerId);
                return new TaskRow(t.Id, t.Title, f?.FullName ?? "—", t.Status.Name(), t.Priority.Name(),
                    t.Deadline, t.EstimateHours, t.LoggedHours, FinanceCalculator.TaskCost(t, f));
            }).ToList());

    public List<PaymentRow> PaymentRows(DateTime? from, DateTime? to, int direction, PaymentStatus? status, Guid? projectId) => Read(s =>
        s.Payments
            .Where(p => (from is null || p.Date.Date >= from.Value.Date) && (to is null || p.Date.Date <= to.Value.Date))
            .Where(p => direction == 0 || p.Direction == direction)
            .Where(p => status is null || p.Status == status)
            .Where(p => projectId is null || p.ProjectId == projectId)
            .OrderByDescending(p => p.Date)
            .Select(p => new PaymentRow(p.Id, p.Date, p.KindName,
                s.Projects.First(x => x.Id == p.ProjectId).Title,
                p is ClientPayment cp
                    ? s.Clients.First(c => c.Id == cp.ClientId).DisplayName()
                    : s.Freelancers.First(f => f.Id == ((FreelancerPayout)p).FreelancerId).FullName,
                p.SignedAmount, p.Method.Name(), p.Status.Name(),
                p is ClientPayment stage ? StageComment(stage) : p.Comment))
            .ToList());

    public List<ClientRow> ClientRows(string search, bool includeArchived) => Read(s =>
        s.Clients.Where(c => includeArchived || c.IsActive)
            .Where(c => Matches(search, c.DisplayName(), c.Phone, c.Email) ||
                        InputRules.DigitsOnly(search).Length >= 5 && InputRules.SamePhone(c.Phone, search))
            .OrderBy(c => c.DisplayName())
            .Select(c => new ClientRow(c.Id, c.DisplayName(), c.Kind.Name(), c.Phone, c.Email,
                s.Projects.Count(p => p.ClientId == c.Id),
                s.Projects.Count(p => p.ClientId == c.Id && p.IsOpen),
                c.IsActive ? "Активний" : "Архів"))
            .ToList());

    public List<FreelancerRow> FreelancerRows(string search, bool includeArchived) => Read(s =>
        s.Freelancers.Where(f => includeArchived || f.IsActive)
            .Where(f => Matches(search, f.FullName, f.Specialization, f.Skills, f.Phone, f.Email))
            .OrderBy(f => f.FullName)
            .Select(f => new FreelancerRow(f.Id, f.FullName, f.Specialization, f.HourlyRate,
                $"{WorkloadRules.ActiveTaskCount(s.Tasks, f.Id)} з {f.MaxActiveTasks}",
                f.Phone, f.Email, f.IsActive ? "Активний" : "Архів"))
            .ToList());

    public List<WorkloadRow> WorkloadRows() => Read(s =>
        s.Freelancers.Where(f => f.IsActive || s.Tasks.Any(t => t.FreelancerId == f.Id))
            .Select(f => FinanceCalculator.ForFreelancer(f, s.Tasks, s.Payments))
            .OrderByDescending(b => b.RemainingHours)
            .Select(b => new WorkloadRow(b.Freelancer.Id, b.Freelancer.FullName, b.Freelancer.Specialization,
                b.ActiveTasks, b.DoneTasks, b.LoggedHours, b.RemainingHours, b.Earned, b.Paid, b.Owed))
            .ToList());

    public List<ProjectFinanceRow> ProjectFinanceRows(bool openOnly) => Read(s =>
        s.Projects.Where(p => !openOnly || p.IsOpen)
            .OrderBy(p => p.Title)
            .Select(p =>
            {
                var f = FinanceCalculator.ForProject(p, s.Tasks, s.Payments, s.Freelancers);
                return new ProjectFinanceRow(p.Id, p.Title, s.Clients.First(c => c.Id == p.ClientId).DisplayName(),
                    p.Status.Name(), f.Budget, f.Received, f.PendingIncoming, f.LaborCost, f.PaidOut, f.Margin, f.ProgressPercent);
            }).ToList());

    /// <summary>Активні завдання з дедлайном у найближчі дні, включно з простроченими.</summary>
    public List<DeadlineRow> UpcomingDeadlines(int days) => Read(s =>
    {
        var today = Today;
        return s.Tasks.Where(t => t.IsActiveWork && t.Deadline.Date <= today.AddDays(days))
            .OrderBy(t => t.Deadline)
            .Select(t => new DeadlineRow(t.Id, t.Deadline, (t.Deadline.Date - today).Days, t.Title,
                s.Projects.First(p => p.Id == t.ProjectId).Title,
                s.Freelancers.FirstOrDefault(f => f.Id == t.FreelancerId)?.FullName ?? "—",
                t.Status.Name()))
            .ToList();
    });

    public DashboardStats Dashboard() => Read(s =>
    {
        var today = Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var open = s.Projects.Where(p => p.Status is ProjectStatus.Active or ProjectStatus.OnHold).ToList();
        var finances = open.Select(p => FinanceCalculator.ForProject(p, s.Tasks, s.Payments, s.Freelancers)).ToList();
        return new DashboardStats(
            ActiveProjects: s.Projects.Count(p => p.Status == ProjectStatus.Active),
            TasksInWork: s.Tasks.Count(t => t.Status is WorkStatus.InProgress or WorkStatus.Review),
            OverdueTasks: s.Tasks.Count(t => t.IsOverdue(today)),
            IncomeThisMonth: s.Payments.OfType<ClientPayment>()
                .Where(p => p.Status == PaymentStatus.Paid && p.Date >= monthStart && p.Date <= today).Sum(p => p.Amount),
            ClientDebt: finances.Sum(f => f.ClientDebt),
            FreelancerDebt: s.Freelancers.Sum(f => FinanceCalculator.ForFreelancer(f, s.Tasks, s.Payments).Owed));
    });

    private static string StageComment(ClientPayment payment)
    {
        var stage = payment.Stage.Name();
        return payment.Comment.Length == 0 || payment.Comment == stage ? stage : $"{stage}: {payment.Comment}";
    }

    private static bool Matches(string search, params string[] fields)
    {
        var text = (search ?? "").Trim();
        return text.Length == 0 || fields.Any(f => f.Contains(text, StringComparison.CurrentCultureIgnoreCase));
    }
}
