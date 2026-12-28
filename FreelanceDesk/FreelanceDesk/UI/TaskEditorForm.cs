using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.UI;

/// <summary>
/// Створення та редагування завдання. Під час вибору виконавця й дедлайну
/// форма одразу перевіряє завантаженість і межі проєкту.
/// </summary>
[DesignerCategory("Code")]
public sealed class TaskEditorForm : EditorForm
{
    private const string AnySpecialization = "Будь-яка";

    private readonly FreelanceService _service;
    private readonly ProjectTask _task;
    private readonly bool _isNew;
    private readonly ComboBox _project = Ui.Combo();
    private readonly TextBox _title = new() { Name = "TitleBox" };
    private readonly TextBox _description = new() { Multiline = true, Height = 60, ScrollBars = ScrollBars.Vertical };
    private readonly ComboBox _priority = Ui.Combo();
    private readonly NumericUpDown _estimate = new()
    {
        Name = "EstimateBox", Minimum = InputRules.MinEstimateHours, Maximum = InputRules.MaxEstimateHours,
        DecimalPlaces = 1, Increment = 0.5m, Value = 4
    };
    private readonly DateTimePicker _deadline = new() { Name = "DeadlineBox", Format = DateTimePickerFormat.Short };
    private readonly ComboBox _specialization = Ui.Combo();
    private readonly ComboBox _freelancer = new() { Name = "FreelancerBox", DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
    private readonly Button _suggest = Ui.Button("Підібрати", width: 96);
    private readonly Label _statusLabel = new() { AutoSize = true, Font = Ui.BoldFont, Margin = new Padding(0, 7, 10, 0) };
    private readonly FlowLayoutPanel _statusPanel = new() { AutoSize = true, WrapContents = false };
    private readonly Label _loggedLabel = new() { AutoSize = true, Margin = new Padding(0, 7, 10, 0) };
    private readonly Button _logTime = Ui.Button("+ Додати час", width: 120);

    public TaskEditorForm(FreelanceService service, Guid? taskId = null, Guid? projectId = null)
        : base(taskId is null ? "FreelanceDesk — Нове завдання" : "FreelanceDesk — Завдання",
               taskId is null ? "Нове завдання" : "Редагування завдання", 360)
    {
        _service = service;
        _isNew = taskId is null;
        _task = taskId is { } id ? service.GetTask(id) : new ProjectTask { ProjectId = projectId ?? Guid.Empty };

        foreach (var p in service.Projects(openOnly: true).Where(p => p.IsOpen || p.Id == _task.ProjectId))
            _project.Items.Add(new Choice<Guid>(p.Id, p.Title));
        foreach (var value in Enum.GetValues<TaskPriority>())
            _priority.Items.Add(new Choice<TaskPriority>(value, value.Name()));
        _specialization.Items.Add(AnySpecialization);
        _specialization.Items.AddRange(service.Freelancers().Select(f => f.Specialization).Distinct().Order().ToArray<object>());
        FillFreelancers();

        AddRow("Проєкт *", _project);
        AddRow("Назва завдання *", _title);
        AddRow("Опис", _description);
        AddRow("Пріоритет", _priority);
        AddRow("Оцінка, год *", _estimate);
        AddRow("Дедлайн", _deadline);
        AddRow("Спеціалізація для підбору", _specialization);
        var freelancerRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        _freelancer.Margin = new Padding(0, 4, 8, 0);
        freelancerRow.Controls.AddRange([_freelancer, _suggest]);
        AddRow("Виконавець", freelancerRow);

        if (!_isNew)
        {
            _project.Enabled = false;
            AddRow("Стан", _statusPanel);
            var logRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            logRow.Controls.AddRange([_loggedLabel, _logTime]);
            AddRow("Витрачено", logRow);
            _logTime.Click += (_, _) => LogTime();
        }

        Changes.Load(LoadValues);
        _suggest.Click += (_, _) => Suggest();
        _freelancer.SelectedIndexChanged += (_, _) => UpdateCheck();
        _deadline.ValueChanged += (_, _) => UpdateCheck();
        _project.SelectedIndexChanged += (_, _) => UpdateCheck();
        UpdateCheck();
    }

    private void FillFreelancers()
    {
        _freelancer.Items.Clear();
        _freelancer.Items.Add(new Choice<Guid?>(null, "— не призначено —"));
        foreach (var f in _service.Freelancers(includeArchived: true).Where(f => f.IsActive || f.Id == _task.FreelancerId))
            _freelancer.Items.Add(new Choice<Guid?>(f.Id, $"{f.FullName} ({f.Specialization})"));
    }

    private void LoadValues()
    {
        _project.SelectedItem = _project.Items.Cast<Choice<Guid>>().FirstOrDefault(c => c.Value == _task.ProjectId);
        if (_project.SelectedItem is null && _project.Items.Count > 0) _project.SelectedIndex = 0;
        _title.Text = _task.Title;
        _description.Text = _task.Description;
        _priority.SelectedItem = _priority.Items.Cast<Choice<TaskPriority>>().First(c => c.Value == _task.Priority);
        _estimate.Value = _task.EstimateHours;
        _deadline.Value = _isNew ? DefaultDeadline() : _task.Deadline;
        _specialization.SelectedIndex = 0;
        _freelancer.SelectedItem = _freelancer.Items.Cast<Choice<Guid?>>().First(c => c.Value == _task.FreelancerId);
        _statusLabel.Text = _task.Status.Name();
        _loggedLabel.Text = $"{_task.LoggedHours:0.##} год з {_task.EstimateHours:0.##} год";
        BuildStatusButtons();
    }

    /// <summary>Типовий дедлайн: тиждень від сьогодні, але не пізніше дедлайну проєкту.</summary>
    private DateTime DefaultDeadline()
    {
        if (SelectedProject is not { } project) return _service.Today.AddDays(7);
        var date = _service.Today.AddDays(7);
        if (date > project.Deadline) date = project.Deadline;
        if (date < project.StartDate) date = project.StartDate;
        return date;
    }

    private Project? SelectedProject =>
        _project.SelectedItem is Choice<Guid> c ? _service.GetProject(c.Value) : null;

    private Guid? SelectedFreelancer => (_freelancer.SelectedItem as Choice<Guid?>)?.Value;

    /// <summary>Перевіряє дедлайн і завантаженість; за порушення блокує збереження.</summary>
    private void UpdateCheck()
    {
        if (SelectedProject is not { } project)
        {
            ShowHint("Оберіть проєкт, до якого належить завдання.", ok: false);
            SaveButton.Enabled = false;
            return;
        }

        if (WorkloadRules.CheckDeadline(project, _deadline.Value) is { } deadlineError)
        {
            ShowHint(deadlineError, ok: false);
            SaveButton.Enabled = false;
            return;
        }

        if (SelectedFreelancer is { } freelancerId && (_isNew || _task.IsActiveWork))
        {
            var check = _service.CheckAssignment(freelancerId, _isNew ? null : _task.Id);
            ShowHint(check.Message, check.Allowed);
            SaveButton.Enabled = check.Allowed;
            return;
        }

        ShowHint($"Дедлайн у межах проєкту ({Ui.Date(project.StartDate)} – {Ui.Date(project.Deadline)}).", ok: true);
        SaveButton.Enabled = _isNew || _task.IsActiveWork;
    }

    /// <summary>Пропонує найменш завантаженого виконавця потрібної спеціалізації.</summary>
    private void Suggest()
    {
        var spec = _specialization.SelectedItem as string;
        var suggestion = _service.SuggestFreelancer(spec == AnySpecialization ? null : spec, _isNew ? null : _task.Id);
        if (suggestion is null)
        {
            Ui.Warn(this, "Немає вільного виконавця: усі активні виконавці досягли ліміту завдань.");
            return;
        }
        _freelancer.SelectedItem = _freelancer.Items.Cast<Choice<Guid?>>().First(c => c.Value == suggestion.Id);
    }

    private void BuildStatusButtons()
    {
        _statusPanel.Controls.Clear();
        _statusPanel.Controls.Add(_statusLabel);
        foreach (var next in StatusRules.Next(_task.Status))
        {
            var text = next switch
            {
                WorkStatus.InProgress when _task.Status == WorkStatus.Review => "Повернути в роботу",
                WorkStatus.InProgress => "Взяти в роботу",
                WorkStatus.Review => "На перевірку",
                WorkStatus.Done => "Прийняти",
                WorkStatus.Cancelled => "Скасувати",
                _ => next.Name()
            };
            var button = Ui.Button(text);
            button.Height = 28;
            button.Click += (_, _) => ChangeStatus(next);
            _statusPanel.Controls.Add(button);
        }
        _logTime.Enabled = _task.Status is WorkStatus.InProgress or WorkStatus.Review;
    }

    private void ChangeStatus(WorkStatus next)
    {
        if (Changes.IsDirty)
        {
            Ui.Warn(this, "Спочатку збережіть або скасуйте зміни полів, а потім змініть стан завдання.");
            return;
        }
        if (next == WorkStatus.Cancelled && !Ui.Confirm(this, $"Скасувати завдання «{_task.Title}»?", "Скасувати завдання", "Ні"))
            return;
        if (!Ui.Try(this, () => _service.ChangeTaskStatus(_task.Id, next))) return;
        ReloadTask();
    }

    private void LogTime()
    {
        var hours = InputDialog.AskNumber(this, "Облік часу", $"Скільки годин витрачено на «{_task.Title}»?",
            InputRules.MinLogHours, InputRules.MaxLogHours, 0.25m, 1);
        if (hours is null) return;
        if (Ui.Try(this, () => _service.LogTime(_task.Id, hours.Value))) ReloadTask();
    }

    private void ReloadTask()
    {
        var fresh = _service.GetTask(_task.Id);
        _task.Status = fresh.Status;
        _task.LoggedHours = fresh.LoggedHours;
        _statusLabel.Text = _task.Status.Name();
        _loggedLabel.Text = $"{_task.LoggedHours:0.##} год з {_task.EstimateHours:0.##} год";
        BuildStatusButtons();
        UpdateCheck();
        DialogResult = DialogResult.None;
    }

    protected override bool Save()
    {
        var ok = Check(_title, _title.Text.Trim().Length > 0, "Вкажіть назву завдання.");
        ok &= Check(_project, SelectedProject is not null, "Оберіть проєкт.");
        if (!ok) return false;

        _task.ProjectId = ((Choice<Guid>)_project.SelectedItem!).Value;
        _task.Title = _title.Text;
        _task.Description = _description.Text.Trim();
        _task.Priority = ((Choice<TaskPriority>)_priority.SelectedItem!).Value;
        _task.EstimateHours = _estimate.Value;
        _task.Deadline = _deadline.Value.Date;
        _task.FreelancerId = SelectedFreelancer;

        if (_isNew) _service.CreateTask(_task);
        else _service.UpdateTask(_task);
        return true;
    }
}
