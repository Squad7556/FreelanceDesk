using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.UI;

/// <summary>Елемент випадного списку зі значенням і підписом.</summary>
public sealed record Choice<T>(T Value, string Text)
{
    public override string ToString() => Text;
}

/// <summary>Додавання й редагування клієнта.</summary>
[DesignerCategory("Code")]
public sealed class ClientEditorForm : EditorForm
{
    private readonly FreelanceService _service;
    private readonly Client _client;
    private readonly bool _isNew;
    private readonly ComboBox _kind = Ui.Combo();
    private readonly TextBox _company = new() { Name = "CompanyBox" };
    private readonly TextBox _name = new() { Name = "NameBox" };
    private readonly TextBox _phone = new() { Name = "PhoneBox", PlaceholderText = "+380 67 123 45 67" };
    private readonly TextBox _email = new() { Name = "EmailBox", PlaceholderText = "name@domain.com" };
    private readonly TextBox _notes = new() { Multiline = true, Height = 60, ScrollBars = ScrollBars.Vertical };

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid SavedId { get; private set; }

    public ClientEditorForm(FreelanceService service, Guid? clientId = null)
        : base(clientId is null ? "FreelanceDesk — Новий клієнт" : "FreelanceDesk — Редагування клієнта",
               clientId is null ? "Новий клієнт" : "Редагування клієнта")
    {
        _service = service;
        _isNew = clientId is null;
        _client = clientId is { } id ? service.GetClient(id) : new Client();

        _kind.Items.AddRange([new Choice<ClientKind>(ClientKind.Individual, ClientKind.Individual.Name()),
                              new Choice<ClientKind>(ClientKind.Company, ClientKind.Company.Name())]);
        AddRow("Тип клієнта", _kind);
        AddRow("Назва компанії *", _company);
        AddRow("ПІБ контактної особи *", _name);
        AddRow("Телефон *", _phone);
        AddRow("Ел. пошта", _email);
        AddRow("Примітки", _notes);
        _kind.SelectedIndexChanged += (_, _) => _company.Enabled = SelectedKind == ClientKind.Company;

        Changes.Load(() =>
        {
            _kind.SelectedIndex = _client.Kind == ClientKind.Company ? 1 : 0;
            _company.Text = _client.CompanyName;
            _name.Text = _client.FullName;
            _phone.Text = _client.Phone;
            _email.Text = _client.Email;
            _notes.Text = _client.Notes;
        });
        HintLabel.Text = "Поля, позначені зірочкою, є обов’язковими.";
    }

    private ClientKind SelectedKind => ((Choice<ClientKind>)_kind.SelectedItem!).Value;

    protected override bool Save()
    {
        var ok = Check(_name, _name.Text.Trim().Length > 0, "Вкажіть ПІБ контактної особи.");
        ok &= Check(_company, SelectedKind == ClientKind.Individual || _company.Text.Trim().Length > 0, "Вкажіть назву компанії.");
        ok &= Check(_phone, InputRules.IsValidPhone(_phone.Text, out var phoneError), phoneError);
        ok &= Check(_email, InputRules.IsValidEmail(_email.Text), "Електронна адреса має формат name@domain.com.");
        if (!ok) return false;

        var similar = _service.FindSimilarClient(_phone.Text, _email.Text, _isNew ? null : _client.Id);
        if (similar is not null && !Ui.Confirm(this,
                $"Знайдено клієнта з таким самим телефоном або ел. поштою: {similar.DisplayName()} ({similar.Phone}).{Environment.NewLine}" +
                "Можливо, це дублікат. Все одно зберегти?", "Зберегти", "Повернутися"))
            return false;

        _client.Kind = SelectedKind;
        _client.CompanyName = _company.Text.Trim();
        _client.FullName = _name.Text;
        _client.Phone = _phone.Text.Trim();
        _client.Email = _email.Text.Trim();
        _client.Notes = _notes.Text.Trim();

        if (_isNew) SavedId = _service.AddClient(_client);
        else { _service.UpdateClient(_client); SavedId = _client.Id; }
        return true;
    }
}

/// <summary>Додавання й редагування виконавця.</summary>
[DesignerCategory("Code")]
public sealed class FreelancerEditorForm : EditorForm
{
    private static readonly string[] Specializations =
        ["Розробник C#/.NET", "Веб-розробник", "Дизайнер UI/UX", "Тестувальник", "Копірайтер", "Маркетолог"];

    private readonly FreelanceService _service;
    private readonly Freelancer _freelancer;
    private readonly bool _isNew;
    private readonly TextBox _name = new() { Name = "NameBox" };
    private readonly ComboBox _specialization = new() { Name = "SpecializationBox", DropDownStyle = ComboBoxStyle.DropDown };
    private readonly TextBox _skills = new();
    private readonly NumericUpDown _rate = new() { Maximum = InputRules.MaxHourlyRate, DecimalPlaces = 2, Increment = 10, ThousandsSeparator = true };
    private readonly NumericUpDown _maxTasks = new() { Minimum = 1, Maximum = InputRules.MaxActiveTasksLimit, Value = 5 };
    private readonly TextBox _phone = new() { Name = "PhoneBox", PlaceholderText = "+380 67 123 45 67" };
    private readonly TextBox _email = new() { Name = "EmailBox", PlaceholderText = "name@domain.com" };

    public FreelancerEditorForm(FreelanceService service, Guid? freelancerId = null)
        : base(freelancerId is null ? "FreelanceDesk — Новий виконавець" : "FreelanceDesk — Редагування виконавця",
               freelancerId is null ? "Новий виконавець" : "Редагування виконавця")
    {
        _service = service;
        _isNew = freelancerId is null;
        _freelancer = freelancerId is { } id ? service.GetFreelancer(id) : new Freelancer();
        _specialization.Items.AddRange(Specializations);

        AddRow("ПІБ *", _name);
        AddRow("Спеціалізація *", _specialization);
        AddRow("Навички", _skills);
        AddRow("Ставка, грн/год", _rate);
        AddRow("Ліміт активних завдань", _maxTasks);
        AddRow("Телефон *", _phone);
        AddRow("Ел. пошта", _email);

        Changes.Load(() =>
        {
            _name.Text = _freelancer.FullName;
            _specialization.Text = _freelancer.Specialization;
            _skills.Text = _freelancer.Skills;
            _rate.Value = _freelancer.HourlyRate;
            _maxTasks.Value = _freelancer.MaxActiveTasks;
            _phone.Text = _freelancer.Phone;
            _email.Text = _freelancer.Email;
        });
        HintLabel.Text = "Ліміт визначає, скільки завдань одночасно можна призначити виконавцю.";
    }

    protected override bool Save()
    {
        var ok = Check(_name, _name.Text.Trim().Length > 0, "Вкажіть ПІБ виконавця.");
        ok &= Check(_specialization, _specialization.Text.Trim().Length > 0, "Вкажіть спеціалізацію.");
        ok &= Check(_phone, InputRules.IsValidPhone(_phone.Text, out var phoneError), phoneError);
        ok &= Check(_email, InputRules.IsValidEmail(_email.Text), "Електронна адреса має формат name@domain.com.");
        if (!ok) return false;

        _freelancer.FullName = _name.Text;
        _freelancer.Specialization = _specialization.Text;
        _freelancer.Skills = _skills.Text.Trim();
        _freelancer.HourlyRate = _rate.Value;
        _freelancer.MaxActiveTasks = (int)_maxTasks.Value;
        _freelancer.Phone = _phone.Text.Trim();
        _freelancer.Email = _email.Text.Trim();

        if (_isNew) _service.AddFreelancer(_freelancer);
        else _service.UpdateFreelancer(_freelancer);
        return true;
    }
}

/// <summary>Зміна пароля менеджера.</summary>
[DesignerCategory("Code")]
public sealed class ChangePasswordForm : EditorForm
{
    private readonly FreelanceService _service;
    private readonly SessionUser _user;
    private readonly TextBox _current = new() { Name = "CurrentBox", UseSystemPasswordChar = true };
    private readonly TextBox _new = new() { Name = "NewBox", UseSystemPasswordChar = true };
    private readonly TextBox _repeat = new() { Name = "RepeatBox", UseSystemPasswordChar = true };

    public ChangePasswordForm(FreelanceService service, SessionUser user)
        : base("FreelanceDesk — Зміна пароля", "Зміна пароля", 260)
    {
        _service = service;
        _user = user;
        AddRow("Поточний пароль", _current);
        AddRow("Новий пароль", _new);
        AddRow("Повтор нового пароля", _repeat);
        HintLabel.Text = $"Новий пароль має містити щонайменше {InputRules.MinPasswordLength} символів.";
    }

    protected override bool Save()
    {
        var ok = Check(_current, _current.Text.Length > 0, "Введіть поточний пароль.");
        ok &= Check(_new, _new.Text.Length >= InputRules.MinPasswordLength,
            $"Пароль має містити щонайменше {InputRules.MinPasswordLength} символів.");
        ok &= Check(_repeat, _repeat.Text == _new.Text, "Повтор не збігається з новим паролем.");
        if (!ok) return false;

        _service.ChangePassword(_user.Id, _current.Text, _new.Text, _repeat.Text);
        Ui.Info(this, "Пароль змінено. Під час наступного входу використовуйте новий пароль.");
        return true;
    }
}
