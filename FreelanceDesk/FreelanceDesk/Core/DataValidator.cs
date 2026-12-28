using FreelanceDesk.Models;

namespace FreelanceDesk.Core;

/// <summary>Перевірка цілісності зв’язків між записами стану.</summary>
public static class DataValidator
{
    public static void EnsureValid(AppState state)
    {
        var problems = Validate(state);
        if (problems.Count > 0)
            throw new InvalidDataException("Дані не пройшли перевірку цілісності: " + string.Join(" ", problems.Take(5)));
    }

    public static List<string> Validate(AppState state)
    {
        var problems = new List<string>();

        if (state.Accounts.Count == 0)
            problems.Add("Немає жодного облікового запису.");

        var clients = Index(state.Clients, "клієнт", problems);
        var freelancers = Index(state.Freelancers, "виконавець", problems);
        var projects = Index(state.Projects, "проєкт", problems);
        var tasks = Index(state.Tasks, "завдання", problems);
        Index(state.Payments, "оплата", problems);
        Index(state.Accounts, "обліковий запис", problems);

        foreach (var p in state.Projects)
        {
            if (!clients.ContainsKey(p.ClientId))
                problems.Add($"Проєкт «{p.Title}» посилається на відсутнього клієнта.");
            if (p.Deadline.Date < p.StartDate.Date)
                problems.Add($"Дедлайн проєкту «{p.Title}» раніший за дату початку.");
        }

        foreach (var t in state.Tasks)
        {
            if (!projects.ContainsKey(t.ProjectId))
                problems.Add($"Завдання «{t.Title}» посилається на відсутній проєкт.");
            if (t.FreelancerId is { } fid && !freelancers.ContainsKey(fid))
                problems.Add($"Завдання «{t.Title}» посилається на відсутнього виконавця.");
        }

        foreach (var pay in state.Payments)
        {
            if (!projects.TryGetValue(pay.ProjectId, out var project))
            {
                problems.Add("Оплата посилається на відсутній проєкт.");
                continue;
            }
            switch (pay)
            {
                case ClientPayment cp when cp.ClientId != project.ClientId:
                    problems.Add($"Оплата за проєкт «{project.Title}» належить іншому клієнту.");
                    break;
                case FreelancerPayout fp:
                    if (!freelancers.ContainsKey(fp.FreelancerId))
                        problems.Add("Виплата посилається на відсутнього виконавця.");
                    if (fp.TaskId is { } tid && (!tasks.TryGetValue(tid, out var task) || task.ProjectId != fp.ProjectId))
                        problems.Add("Виплата посилається на завдання іншого проєкту.");
                    break;
            }
        }

        return problems;
    }

    /// <summary>Будує словник сутностей за ідентифікатором і фіксує повтори.</summary>
    private static Dictionary<Guid, T> Index<T>(IEnumerable<T> items, string name, List<string> problems)
        where T : Entity
    {
        var map = new Dictionary<Guid, T>();
        foreach (var item in items)
        {
            if (item.Id == Guid.Empty || !map.TryAdd(item.Id, item))
                problems.Add($"Повторний або порожній ідентифікатор: {name}.");
        }
        return map;
    }
}
