using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.UI;

/// <summary>
/// Реєстрація оплати клієнта або виплати виконавцю. Форма показує доступний
/// ліміт і блокує збереження, якщо сума його перевищує.
/// </summary>
[DesignerCategory("Code")]
public sealed class PaymentEditorForm : EditorForm
{
    private readonly FreelanceService _service;
    private readonly bool _isClientPayment;
    private readonly ComboBox _project = Ui.Combo();
    private readonly TextBox _client = new() { ReadOnly = true, BackColor = Color.FromArgb(246, 247, 250) };
    private readonly ComboBox _stage = Ui.Combo();
    private readonly ComboBox _freelancer = Ui.Combo();
    private readonly ComboBox _task = Ui.Combo();
    private readonly NumericUpDown _amount = new()
    {
        Name = "AmountBox", Maximum = InputRules.MaxBudget, DecimalPlaces = 2, Increment = 500, ThousandsSeparator = true, Width = 180
    };
    private readonly Button _fillLimit = Ui.Button("Уся сума", width: 100);
    private readonly DateTimePicker _date = new() { Format = DateTimePickerFormat.Short };
    private readonly ComboBox _method = Ui.Combo();
    private readonly ComboBox _status = Ui.Combo();
    private readonly TextBox _comment = new();
    private decimal _limit;

    public PaymentEditorForm(FreelanceService service, bool clientPayment, Guid? projectId = null)
        : base(clientPayment ? "FreelanceDesk — Оплата клієнта" : "FreelanceDesk — Виплата виконавцю",
               clientPayment ? "Надходження від клієнта" : "Виплата виконавцю")
    {
        _service = service;
        _isClientPayment = clientPayment;

        var projects = service.Projects().Where(p => p.Status != ProjectStatus.Cancelled &&
            (clientPayment || service.ProjectFreelancers(p.Id).Count > 0));
        foreach (var p in projects)
            _project.Items.Add(new Choice<Guid>(p.Id, p.Title));
        foreach (var m in Enum.GetValues<PaymentMethod>())
            _method.Items.Add(new Choice<PaymentMethod>(m, m.Name()));
        _status.Items.AddRange([new Choice<PaymentStatus>(PaymentStatus.Pending, PaymentStatus.Pending.Name()),
                                new Choice<PaymentStatus>(PaymentStatus.Paid, PaymentStatus.Paid.Name())]);

        AddRow("Проєкт *", _project);
        if (clientPayment)
        {
            foreach (var s in Enum.GetValues<PaymentStage>())
                _stage.Items.Add(new Choice<PaymentStage>(s, s.Name()));
            AddRow("Клієнт", _client);
            AddRow("Етап оплати", _stage);
        }
        else
        {
            AddRow("Виконавець *", _freelancer);
            AddRow("Завдання", _task);
        }
        var amountRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        _amount.Margin = new Padding(0, 4, 8, 0);
        amountRow.Controls.AddRange([_amount, _fillLimit]);
        AddRow("Сума, грн *", amountRow);
        AddRow("Дата", _date);
        AddRow("Спосіб оплати", _method);
        AddRow("Стан", _status);
        AddRow("Коментар", _comment);

        _project.SelectedIndexChanged += (_, _) => ProjectChanged();
        _freelancer.SelectedIndexChanged += (_, _) => FreelancerChanged();
        _amount.ValueChanged += (_, _) => UpdateCheck();
        _fillLimit.Click += (_, _) => _amount.Value = Math.Min(_limit, _amount.Maximum);

        Changes.Load(() =>
        {
            _project.SelectedItem = _project.Items.Cast<Choice<Guid>>().FirstOrDefault(c => c.Value == projectId);
            if (_project.SelectedItem is null && _project.Items.Count > 0) _project.SelectedIndex = 0;
            if (clientPayment) _stage.SelectedIndex = 0;
            _method.SelectedIndex = clientPayment ? 0 : 1;
            _status.SelectedIndex = 1;
            _date.Value = service.Today;
        });
        UpdateCheck();
    }

    private Guid? ProjectId => (_project.SelectedItem as Choice<Guid>)?.Value;
    private Guid? FreelancerId => (_freelancer.SelectedItem as Choice<Guid>)?.Value;

    private void ProjectChanged()
    {
        if (ProjectId is not { } projectId) return;
        if (_isClientPayment)
        {
            _client.Text = _service.ClientName(_service.GetProject(projectId).ClientId);
        }
        else
        {
            _freelancer.Items.Clear();
            foreach (var f in _service.ProjectFreelancers(projectId))
                _freelancer.Items.Add(new Choice<Guid>(f.Id, f.FullName));
            if (_freelancer.Items.Count > 0) _freelancer.SelectedIndex = 0;
        }
        UpdateCheck();
    }

    private void FreelancerChanged()
    {
        _task.Items.Clear();
        _task.Items.Add(new Choice<Guid?>(null, "— за кілька завдань —"));
        if (ProjectId is { } projectId && FreelancerId is { } freelancerId)
        {
            foreach (var t in _service.Tasks(projectId).Where(t => t.FreelancerId == freelancerId && t.Status == WorkStatus.Done))
                _task.Items.Add(new Choice<Guid?>(t.Id, t.Title));
        }
        _task.SelectedIndex = 0;
        UpdateCheck();
    }

    /// <summary>Обчислює ліміт суми та блокує збереження в разі перевищення.</summary>
    private void UpdateCheck()
    {
        if (ProjectId is not { } projectId)
        {
            ShowHint("Немає проєктів, для яких можна зареєструвати оплату.", ok: false);
            SaveButton.Enabled = false;
            return;
        }

        string limitText;
        if (_isClientPayment)
        {
            _limit = _service.RemainingBudget(projectId);
            limitText = $"Залишок бюджету до оплати: {Ui.Money(_limit)}.";
        }
        else if (FreelancerId is { } freelancerId)
        {
            _limit = _service.OwedToFreelancer(freelancerId, projectId);
            limitText = $"Заборгованість перед виконавцем за виконані завдання: {Ui.Money(_limit)}.";
        }
        else
        {
            ShowHint("Оберіть виконавця.", ok: false);
            SaveButton.Enabled = false;
            return;
        }

        if (_amount.Value > _limit)
        {
            ShowHint($"{limitText} Сума {Ui.Money(_amount.Value)} перевищує допустиму.", ok: false);
            SaveButton.Enabled = false;
        }
        else
        {
            ShowHint(limitText, ok: _limit > 0);
            SaveButton.Enabled = _limit > 0;
        }
    }

    protected override bool Save()
    {
        if (!Check(_amount, _amount.Value > 0, "Сума має бути більшою за нуль.")) return false;

        var status = ((Choice<PaymentStatus>)_status.SelectedItem!).Value;
        var method = ((Choice<PaymentMethod>)_method.SelectedItem!).Value;
        if (_isClientPayment)
        {
            _service.AddClientPayment(new ClientPayment
            {
                ProjectId = ProjectId!.Value, Amount = _amount.Value, Date = _date.Value.Date, Method = method,
                Status = status, Comment = _comment.Text.Trim(), Stage = ((Choice<PaymentStage>)_stage.SelectedItem!).Value
            });
        }
        else
        {
            if (!Check(_freelancer, FreelancerId is not null, "Оберіть виконавця.")) return false;
            _service.AddPayout(new FreelancerPayout
            {
                ProjectId = ProjectId!.Value, FreelancerId = FreelancerId!.Value, Amount = _amount.Value,
                Date = _date.Value.Date, Method = method, Status = status, Comment = _comment.Text.Trim(),
                TaskId = (_task.SelectedItem as Choice<Guid?>)?.Value
            });
        }
        return true;
    }
}
