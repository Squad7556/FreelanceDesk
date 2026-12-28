using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.Core;

/// <summary>Команди проєктів і завдань.</summary>
public sealed partial class FreelanceService
{
    // ---------- Проєкти ----------

    public Guid CreateProject(Project project)
    {
        if (project.Status is not (ProjectStatus.Draft or ProjectStatus.Active))
            throw new DomainException("Новий проєкт може бути лише чернеткою або активним.");

        var copy = Copy(project);
        copy.CreatedAt = Now;
        Write(s =>
        {
            var client = Require(s.Clients, copy.ClientId, "Клієнта");
            if (!client.IsActive)
                throw new DomainException($"Клієнт {client.FullName} перебуває в архіві.");
            ValidateProjectDates(copy);
            s.Projects.Add(copy);
        });
        return copy.Id;
    }

    public void UpdateProject(Project project)
    {
        ValidateProjectDates(project);
        Write(s =>
        {
            var target = Require(s.Projects, project.Id, "Проєкт");
            if (!target.IsOpen)
                throw new DomainException("Завершений або скасований проєкт не можна редагувати.");

            var client = Require(s.Clients, project.ClientId, "Клієнта");
            if (project.ClientId != target.ClientId)
            {
                if (!client.IsActive)
                    throw new DomainException($"Клієнт {client.FullName} перебуває в архіві.");
                if (s.Payments.OfType<ClientPayment>().Any(p => p.ProjectId == target.Id && p.Counts))
                    throw new DomainException("Клієнта не можна змінити, бо за проєктом уже є оплати.");
            }

            var paid = s.Payments.OfType<ClientPayment>().Where(p => p.ProjectId == target.Id && p.Counts).Sum(p => p.Amount);
            if (project.Budget < paid)
                throw new DomainException($"Бюджет не може бути меншим за суму внесених оплат ({paid:N2} грн).");

            var lateTask = s.Tasks.FirstOrDefault(t => t.ProjectId == target.Id && t.IsActiveWork &&
                (t.Deadline.Date > project.Deadline.Date || t.Deadline.Date < project.StartDate.Date));
            if (lateTask is not null)
                throw new DomainException($"Дедлайн завдання «{lateTask.Title}» виходить за нові межі проєкту.");

            target.Title = project.Title;
            target.Description = project.Description.Trim();
            target.ClientId = project.ClientId;
            target.Budget = project.Budget;
            target.StartDate = project.StartDate.Date;
            target.Deadline = project.Deadline.Date;
        });
    }

    /// <summary>Переводить проєкт в інший стан з перевіркою переходу та умов завершення.</summary>
    public void ChangeProjectStatus(Guid projectId, ProjectStatus newStatus, string reason = "")
    {
        Write(s =>
        {
            var project = Require(s.Projects, projectId, "Проєкт");
            if (!StatusRules.CanChange(project.Status, newStatus))
                throw new DomainException(
                    $"Перехід зі стану «{project.Status.Name()}» у стан «{newStatus.Name()}» не передбачено.");

            var tasks = s.Tasks.Where(t => t.ProjectId == projectId).ToList();
            switch (newStatus)
            {
                case ProjectStatus.Completed:
                    var open = tasks.Count(t => t.IsActiveWork);
                    if (open > 0)
                        throw new DomainException($"Неможливо завершити проєкт: залишилося {open} незакритих завдань.");
                    if (!tasks.Any(t => t.Status == WorkStatus.Done))
                        throw new DomainException("Неможливо завершити проєкт без жодного виконаного завдання.");
                    project.ClosedAt = Now;
                    break;

                case ProjectStatus.Cancelled:
                    foreach (var t in tasks.Where(t => t.IsActiveWork))
                        t.Status = WorkStatus.Cancelled;
                    foreach (var p in s.Payments.Where(p => p.ProjectId == projectId && p.Status == PaymentStatus.Pending))
                        p.Status = PaymentStatus.Cancelled;
                    project.ClosedAt = Now;
                    project.CloseReason = reason.Trim();
                    break;

                case ProjectStatus.Active when project.Status == ProjectStatus.Draft:
                    if (project.Deadline.Date < Today)
                        throw new DomainException("Дедлайн проєкту вже минув. Змініть дедлайн перед активацією.");
                    break;
            }
            project.Status = newStatus;
        });
    }

    public void DeleteProject(Guid projectId)
    {
        Write(s =>
        {
            var project = Require(s.Projects, projectId, "Проєкт");
            if (project.Status != ProjectStatus.Draft || s.Tasks.Any(t => t.ProjectId == projectId) ||
                s.Payments.Any(p => p.ProjectId == projectId))
                throw new DomainException("Видалити можна лише чернетку без завдань і оплат. Інші проєкти скасовують.");
            s.Projects.Remove(project);
        });
    }

    private static void ValidateProjectDates(Project project)
    {
        Guard.Required(project.Title, "Назва проєкту");
        Guard.InRange(project.Budget, 1, InputRules.MaxBudget, "Бюджет");
        if (project.Deadline.Date < project.StartDate.Date)
            throw new DomainException("Дедлайн проєкту не може бути раніше дати початку.");
    }

    // ---------- Завдання ----------

    public Guid CreateTask(ProjectTask task)
    {
        var copy = Copy(task);
        copy.Status = WorkStatus.New;
        copy.LoggedHours = 0;
        copy.CreatedAt = Now;
        Write(s =>
        {
            ValidateTask(s, copy);
            s.Tasks.Add(copy);
        });
        return copy.Id;
    }

    public void UpdateTask(ProjectTask task)
    {
        Write(s =>
        {
            var target = Require(s.Tasks, task.Id, "Завдання");
            if (!target.IsActiveWork)
                throw new DomainException("Виконане або скасоване завдання не можна редагувати.");
            if (task.ProjectId != target.ProjectId)
                throw new DomainException("Завдання не можна перенести до іншого проєкту.");
            if (task.FreelancerId is null && target.Status != WorkStatus.New)
                throw new DomainException("Завдання в роботі має мати виконавця.");

            target.Title = task.Title;
            target.Description = task.Description.Trim();
            target.Priority = task.Priority;
            target.EstimateHours = task.EstimateHours;
            target.Deadline = task.Deadline.Date;
            target.FreelancerId = task.FreelancerId;
            ValidateTask(s, target);
        });
    }

    /// <summary>Змінює стан завдання згідно з дозволеними переходами.</summary>
    public void ChangeTaskStatus(Guid taskId, WorkStatus newStatus)
    {
        Write(s =>
        {
            var task = Require(s.Tasks, taskId, "Завдання");
            var project = Require(s.Projects, task.ProjectId, "Проєкт");
            if (!StatusRules.CanChange(task.Status, newStatus))
                throw new DomainException(
                    $"Перехід «{task.Status.Name()}» → «{newStatus.Name()}» для завдання не передбачено.");

            if (newStatus is WorkStatus.InProgress or WorkStatus.Review or WorkStatus.Done)
            {
                if (project.Status != ProjectStatus.Active)
                    throw new DomainException($"Проєкт «{project.Title}» не активний ({project.Status.Name()}).");
                if (task.FreelancerId is null)
                    throw new DomainException("Спочатку призначте виконавця завдання.");
            }
            if (newStatus == WorkStatus.Done && task.LoggedHours <= 0)
                throw new DomainException("Перед завершенням завдання внесіть витрачений час.");

            task.Status = newStatus;
            task.CompletedAt = newStatus == WorkStatus.Done ? Now : null;
        });
    }

    /// <summary>Додає витрачений час до завдання, яке перебуває в роботі або на перевірці.</summary>
    public void LogTime(Guid taskId, decimal hours)
    {
        Guard.InRange(hours, InputRules.MinLogHours, InputRules.MaxLogHours, "Години");
        Write(s =>
        {
            var task = Require(s.Tasks, taskId, "Завдання");
            if (task.Status is not (WorkStatus.InProgress or WorkStatus.Review))
                throw new DomainException("Облік часу доступний лише для завдань у роботі або на перевірці.");
            task.LoggedHours += hours;
        });
    }

    public void DeleteTask(Guid taskId)
    {
        Write(s =>
        {
            var task = Require(s.Tasks, taskId, "Завдання");
            if (task.Status != WorkStatus.New || task.LoggedHours > 0 ||
                s.Payments.OfType<FreelancerPayout>().Any(p => p.TaskId == taskId))
                throw new DomainException("Видалити можна лише нове завдання без обліку часу й виплат. Інші завдання скасовують.");
            s.Tasks.Remove(task);
        });
    }

    /// <summary>Перевірки завдання, що залежать від проєкту та завантаженості виконавця.</summary>
    private static void ValidateTask(AppState s, ProjectTask task)
    {
        var project = Require(s.Projects, task.ProjectId, "Проєкт");
        if (!project.IsOpen)
            throw new DomainException($"Проєкт «{project.Title}» закрито, додавати чи змінювати завдання не можна.");

        if (WorkloadRules.CheckDeadline(project, task.Deadline) is { } deadlineError)
            throw new DomainException(deadlineError);

        if (task.FreelancerId is { } freelancerId)
        {
            var freelancer = Require(s.Freelancers, freelancerId, "Виконавця");
            var check = WorkloadRules.CheckAssignment(freelancer, s.Tasks, task.Id);
            if (!check.Allowed)
                throw new DomainException(check.Message);
        }
    }
}
