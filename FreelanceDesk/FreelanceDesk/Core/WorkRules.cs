using FreelanceDesk.Models;

namespace FreelanceDesk.Core;

/// <summary>Результат перевірки призначення виконавця.</summary>
public sealed record AssignmentCheck(bool Allowed, string Message, int ActiveTasks, decimal RemainingHours);

/// <summary>Правила завантаженості виконавців і строків завдань.</summary>
public static class WorkloadRules
{
    /// <summary>Кількість активних завдань виконавця без урахування редагованого завдання.</summary>
    public static int ActiveTaskCount(IEnumerable<ProjectTask> tasks, Guid freelancerId, Guid? excludeTaskId = null) =>
        tasks.Count(t => t.FreelancerId == freelancerId && t.IsActiveWork && t.Id != excludeTaskId);

    /// <summary>Сума залишкових годин за активними завданнями виконавця.</summary>
    public static decimal RemainingHours(IEnumerable<ProjectTask> tasks, Guid freelancerId, Guid? excludeTaskId = null) =>
        tasks.Where(t => t.FreelancerId == freelancerId && t.IsActiveWork && t.Id != excludeTaskId)
             .Sum(t => t.RemainingHours);

    /// <summary>Перевіряє, чи можна призначити виконавцю ще одне активне завдання.</summary>
    public static AssignmentCheck CheckAssignment(Freelancer freelancer, IEnumerable<ProjectTask> tasks, Guid? excludeTaskId = null)
    {
        var list = tasks as IReadOnlyCollection<ProjectTask> ?? tasks.ToList();
        var count = ActiveTaskCount(list, freelancer.Id, excludeTaskId);
        var hours = RemainingHours(list, freelancer.Id, excludeTaskId);

        if (!freelancer.IsActive)
            return new(false, $"Виконавець {freelancer.FullName} перебуває в архіві.", count, hours);

        if (count >= freelancer.MaxActiveTasks)
            return new(false,
                $"У виконавця {freelancer.FullName} уже {count} активних завдань із {freelancer.MaxActiveTasks} допустимих. " +
                "Оберіть іншого виконавця або завершіть одне із завдань.", count, hours);

        return new(true,
            $"Активних завдань: {count} з {freelancer.MaxActiveTasks}, залишок робіт: {hours:0.##} год.", count, hours);
    }

    /// <summary>Повертає опис порушення, якщо дедлайн завдання виходить за межі проєкту.</summary>
    public static string? CheckDeadline(Project project, DateTime deadline)
    {
        if (deadline.Date < project.StartDate.Date)
            return $"Дедлайн завдання не може бути раніше початку проєкту ({project.StartDate:dd.MM.yyyy}).";
        if (deadline.Date > project.Deadline.Date)
            return $"Дедлайн завдання не може бути пізніше дедлайну проєкту ({project.Deadline:dd.MM.yyyy}).";
        return null;
    }

    /// <summary>
    /// Підбирає найменш завантаженого активного виконавця. Спершу розглядаються
    /// виконавці потрібної спеціалізації, а за їх відсутності — усі доступні.
    /// </summary>
    public static Freelancer? SuggestFreelancer(
        IEnumerable<Freelancer> freelancers, IEnumerable<ProjectTask> tasks,
        string? specialization, Guid? excludeTaskId = null)
    {
        var taskList = tasks.ToList();
        var available = freelancers
            .Where(f => CheckAssignment(f, taskList, excludeTaskId).Allowed)
            .ToList();

        if (!string.IsNullOrWhiteSpace(specialization))
        {
            var matching = available
                .Where(f => f.Specialization.Contains(specialization.Trim(), StringComparison.CurrentCultureIgnoreCase))
                .ToList();
            if (matching.Count > 0) available = matching;
        }

        return available
            .OrderBy(f => RemainingHours(taskList, f.Id, excludeTaskId))
            .ThenBy(f => ActiveTaskCount(taskList, f.Id, excludeTaskId))
            .ThenBy(f => f.HourlyRate)
            .FirstOrDefault();
    }
}

/// <summary>Допустимі переходи між станами проєктів і завдань.</summary>
public static class StatusRules
{
    private static readonly Dictionary<ProjectStatus, ProjectStatus[]> ProjectTransitions = new()
    {
        [ProjectStatus.Draft] = [ProjectStatus.Active, ProjectStatus.Cancelled],
        [ProjectStatus.Active] = [ProjectStatus.OnHold, ProjectStatus.Completed, ProjectStatus.Cancelled],
        [ProjectStatus.OnHold] = [ProjectStatus.Active, ProjectStatus.Cancelled],
        [ProjectStatus.Completed] = [],
        [ProjectStatus.Cancelled] = []
    };

    private static readonly Dictionary<WorkStatus, WorkStatus[]> TaskTransitions = new()
    {
        [WorkStatus.New] = [WorkStatus.InProgress, WorkStatus.Cancelled],
        [WorkStatus.InProgress] = [WorkStatus.Review, WorkStatus.Cancelled],
        [WorkStatus.Review] = [WorkStatus.Done, WorkStatus.InProgress, WorkStatus.Cancelled],
        [WorkStatus.Done] = [],
        [WorkStatus.Cancelled] = []
    };

    public static IReadOnlyList<ProjectStatus> Next(ProjectStatus status) => ProjectTransitions[status];
    public static IReadOnlyList<WorkStatus> Next(WorkStatus status) => TaskTransitions[status];

    public static bool CanChange(ProjectStatus from, ProjectStatus to) => ProjectTransitions[from].Contains(to);
    public static bool CanChange(WorkStatus from, WorkStatus to) => TaskTransitions[from].Contains(to);
}
