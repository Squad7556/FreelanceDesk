using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.UI;

/// <summary>Створення й редагування проєкту.</summary>
[DesignerCategory("Code")]
public sealed class ProjectEditorForm : EditorForm
{
    private readonly FreelanceService _service;
    private readonly Project _project;
    private readonly bool _isNew;
    private readonly ComboBox _client = Ui.Combo();
    private readonly TextBox _title = new() { Name = "TitleBox" };
    private readonly TextBox _description = new() { Multiline = true, Height = 70, ScrollBars = ScrollBars.Vertical };
    private readonly NumericUpDown _budget = new()
    {
        Name = "BudgetBox", Minimum = 0, Maximum = InputRules.MaxBudget, DecimalPlaces = 2, Increment = 1000, ThousandsSeparator = true
    };
    private readonly DateTimePicker _start = new() { Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _deadline = new() { Name = "DeadlineBox", Format = DateTimePickerFormat.Short };
    private readonly ComboBox _status = Ui.Combo();

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid SavedId { get; private set; }

    public ProjectEditorForm(FreelanceService service, Guid? projectId = null, Guid? clientId = null)
        : base(projectId is null ? "FreelanceDesk — Новий проєкт" : "FreelanceDesk — Редагування проєкту",
               projectId is null ? "Новий проєкт" : "Редагування проєкту")
    {
        _service = service;
        _isNew = projectId is null;
        _project = projectId is { } id
            ? service.GetProject(id)
            : new Project { StartDate = service.Today, Deadline = service.Today.AddDays(30) };

        foreach (var c in service.Clients().Where(c => c.IsActive || c.Id == _project.ClientId))
            _client.Items.Add(new Choice<Guid>(c.Id, c.DisplayName()));
        _status.Items.AddRange([new Choice<ProjectStatus>(ProjectStatus.Draft, ProjectStatus.Draft.Name()),
                                new Choice<ProjectStatus>(ProjectStatus.Active, ProjectStatus.Active.Name())]);

        AddRow("Клієнт *", _client);
        AddRow("Назва проєкту *", _title);
        AddRow("Опис", _description);
        AddRow("Бюджет, грн *", _budget);
        AddRow("Дата початку", _start);
        AddRow("Дедлайн", _deadline);
        if (_isNew) AddRow("Початковий стан", _status);

        Changes.Load(() =>
        {
            var preselect = clientId ?? _project.ClientId;
            _client.SelectedItem = _client.Items.Cast<Choice<Guid>>().FirstOrDefault(c => c.Value == preselect);
            _title.Text = _project.Title;
            _description.Text = _project.Description;
            _budget.Value = Math.Min(_project.Budget, InputRules.MaxBudget);
            _start.Value = _project.StartDate;
            _deadline.Value = _project.Deadline;
            _status.SelectedIndex = 0;
        });

        _start.ValueChanged += (_, _) => UpdateHint();
        _deadline.ValueChanged += (_, _) => UpdateHint();
        _budget.ValueChanged += (_, _) => UpdateHint();
        UpdateHint();
    }

    /// <summary>Підказка з тривалістю проєкту; блокує збереження за неправильних дат.</summary>
    private void UpdateHint()
    {
        var days = (_deadline.Value.Date - _start.Value.Date).Days;
        if (days < 0)
        {
            ShowHint("Дедлайн не може бути раніше дати початку.", ok: false);
            SaveButton.Enabled = false;
            return;
        }
        SaveButton.Enabled = true;
        var perDay = days > 0 ? _budget.Value / days : _budget.Value;
        ShowHint($"Тривалість: {days} дн. Середній бюджет на день: {Ui.Money(Math.Round(perDay, 2))}.", ok: true);
    }

    protected override bool Save()
    {
        var ok = Check(_client, _client.SelectedItem is not null, "Оберіть клієнта.");
        ok &= Check(_title, _title.Text.Trim().Length > 0, "Вкажіть назву проєкту.");
        ok &= Check(_budget, _budget.Value >= 1, "Бюджет має бути більшим за нуль.");
        if (!ok) return false;

        _project.ClientId = ((Choice<Guid>)_client.SelectedItem!).Value;
        _project.Title = _title.Text;
        _project.Description = _description.Text.Trim();
        _project.Budget = _budget.Value;
        _project.StartDate = _start.Value.Date;
        _project.Deadline = _deadline.Value.Date;

        if (_isNew)
        {
            _project.Status = ((Choice<ProjectStatus>)_status.SelectedItem!).Value;
            SavedId = _service.CreateProject(_project);
        }
        else
        {
            _service.UpdateProject(_project);
            SavedId = _project.Id;
        }
        return true;
    }
}
