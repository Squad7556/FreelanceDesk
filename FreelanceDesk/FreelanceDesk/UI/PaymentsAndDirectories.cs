using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;

namespace FreelanceDesk.UI;

/// <summary>Сторінка «Оплати»: надходження, виплати й підсумки за період.</summary>
[DesignerCategory("Code")]
public sealed class PaymentsPage : PageBase
{
    private readonly ComboBox _direction = Ui.Combo(170);
    private readonly ComboBox _status = Ui.Combo(140);
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(0, 4, 6, 0) };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(0, 4, 8, 0) };
    private readonly DataGridView _grid = Ui.Grid();
    private readonly Label _totals = new() { Dock = DockStyle.Bottom, Height = 34, Font = Ui.BoldFont, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0), BackColor = Color.FromArgb(246, 247, 250) };

    public PaymentsPage(FreelanceService service)
        : base(service, "Оплати", "Надходження від клієнтів (+) і виплати виконавцям (−) за обраний період.")
    {
        _direction.Items.AddRange([new Choice<int>(0, "Усі оплати"), new Choice<int>(1, "Надходження"), new Choice<int>(-1, "Виплати")]);
        _direction.SelectedIndex = 0;
        _status.Items.Add(new Choice<PaymentStatus?>(null, "Усі стани"));
        foreach (var s in Enum.GetValues<PaymentStatus>()) _status.Items.Add(new Choice<PaymentStatus?>(s, s.Name()));
        _status.SelectedIndex = 0;
        _from.Value = service.Today.AddMonths(-3);
        _to.Value = service.Today.AddMonths(1);

        var income = Ui.Button("+ Оплата клієнта", primary: true);
        var payout = Ui.Button("+ Виплата виконавцю", primary: true);
        var paid = Ui.Button("Позначити оплаченою");
        var cancel = Ui.Button("Скасувати оплату");
        var export = Ui.Button("Експорт CSV");
        Toolbar.Controls.AddRange([income, payout, paid, cancel, export, _direction, _status,
            new Label { Text = "з", AutoSize = true, Margin = new Padding(0, 8, 4, 0) }, _from,
            new Label { Text = "по", AutoSize = true, Margin = new Padding(0, 8, 4, 0) }, _to]);
        Body.Controls.Add(_grid);
        Body.Controls.Add(_totals);

        foreach (var c in new Control[] { _direction, _status }) ((ComboBox)c).SelectedIndexChanged += (_, _) => RefreshData();
        _from.ValueChanged += (_, _) => RefreshData();
        _to.ValueChanged += (_, _) => RefreshData();
        income.Click += (_, _) => { using var f = new PaymentEditorForm(Service, clientPayment: true); f.ShowDialog(this); };
        payout.Click += (_, _) => { using var f = new PaymentEditorForm(Service, clientPayment: false); f.ShowDialog(this); };
        paid.Click += (_, _) => { if (Ui.Selected<PaymentRow>(_grid) is { } r) Ui.Try(this, () => Service.MarkPaymentPaid(r.Id)); };
        cancel.Click += (_, _) => CancelSelected();
        export.Click += (_, _) => CsvExport.ExportWithDialog(this, _grid, "payments");
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not PaymentRow row) return;
            if (row.Status == PaymentStatus.Cancelled.Name()) e.CellStyle!.ForeColor = Color.Gray;
            else if (_grid.Columns[e.ColumnIndex].DataPropertyName == nameof(PaymentRow.Amount))
                e.CellStyle!.ForeColor = row.Amount >= 0 ? Ui.Success : Ui.Danger;
        };
    }

    public override void RefreshData()
    {
        var rows = Service.PaymentRows(_from.Value, _to.Value, ((Choice<int>)_direction.SelectedItem!).Value,
            ((Choice<PaymentStatus?>)_status.SelectedItem!).Value, null);
        Ui.Bind(_grid, rows, r => r.Id);
        var counted = rows.Where(r => r.Status == PaymentStatus.Paid.Name()).ToList();
        var incoming = counted.Where(r => r.Amount > 0).Sum(r => r.Amount);
        var outgoing = -counted.Where(r => r.Amount < 0).Sum(r => r.Amount);
        _totals.Text = $"Проведено за період: надійшло {Ui.Money(incoming)}   •   виплачено {Ui.Money(outgoing)}   •   сальдо {Ui.Money(incoming - outgoing)}";
    }

    private void CancelSelected()
    {
        if (Ui.Selected<PaymentRow>(_grid) is not { } row) return;
        var reason = InputDialog.AskText(this, "Скасування оплати", $"Причина скасування оплати на суму {Ui.Money(Math.Abs(row.Amount))}:");
        if (reason is not null) Ui.Try(this, () => Service.CancelPayment(row.Id, reason));
    }
}

public enum DirectoryKind { Clients, Freelancers }

/// <summary>Довідник клієнтів або виконавців із пошуком, архівом і видаленням.</summary>
[DesignerCategory("Code")]
public sealed class DirectoryPage : PageBase
{
    private readonly DirectoryKind _kind;
    private readonly TextBox _search;
    private readonly CheckBox _archived = new() { Text = "Показати архів", AutoSize = true, Margin = new Padding(0, 8, 12, 0) };
    private readonly DataGridView _grid = Ui.Grid();

    public DirectoryPage(FreelanceService service, DirectoryKind kind)
        : base(service, kind == DirectoryKind.Clients ? "Клієнти" : "Виконавці",
               kind == DirectoryKind.Clients
                   ? "Замовники проєктів. Пошук за назвою, ПІБ, телефоном або ел. поштою."
                   : "Фрилансери, яким призначають завдання. Пошук за ПІБ, спеціалізацією чи навичками.")
    {
        _kind = kind;
        _search = Ui.SearchBox(kind == DirectoryKind.Clients ? "ПІБ, компанія або телефон" : "ПІБ, спеціалізація або навички");
        var add = Ui.Button("+ Додати", primary: true);
        var edit = Ui.Button("Редагувати");
        var archive = Ui.Button("В архів");
        var restore = Ui.Button("Відновити");
        var delete = Ui.Button("Видалити");
        var export = Ui.Button("Експорт CSV");
        Toolbar.Controls.AddRange([add, edit, archive, restore, delete, export, _search, _archived]);
        Body.Controls.Add(_grid);

        _search.TextChanged += (_, _) => RefreshData();
        _archived.CheckedChanged += (_, _) => RefreshData();
        add.Click += (_, _) => OpenEditor(null);
        edit.Click += (_, _) => { if (SelectedId is { } id) OpenEditor(id); };
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && SelectedId is { } id) OpenEditor(id); };
        archive.Click += (_, _) => SetActive(false);
        restore.Click += (_, _) => SetActive(true);
        delete.Click += (_, _) => DeleteSelected();
        export.Click += (_, _) => CsvExport.ExportWithDialog(this, _grid, kind == DirectoryKind.Clients ? "clients" : "freelancers");
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Rows[e.RowIndex].Cells[_grid.Columns.Count - 1].Value as string == "Архів")
                e.CellStyle!.ForeColor = Color.Gray;
        };
    }

    private Guid? SelectedId => _grid.CurrentRow?.DataBoundItem switch
    {
        ClientRow c => c.Id,
        FreelancerRow f => f.Id,
        _ => null
    };

    private string SelectedName => _grid.CurrentRow?.DataBoundItem switch
    {
        ClientRow c => c.Name,
        FreelancerRow f => f.Name,
        _ => ""
    };

    public override void RefreshData()
    {
        if (_kind == DirectoryKind.Clients)
            Ui.Bind(_grid, Service.ClientRows(_search.Text, _archived.Checked), r => r.Id);
        else
            Ui.Bind(_grid, Service.FreelancerRows(_search.Text, _archived.Checked), r => r.Id);
    }

    private void OpenEditor(Guid? id)
    {
        using Form form = _kind == DirectoryKind.Clients
            ? new ClientEditorForm(Service, id)
            : new FreelancerEditorForm(Service, id);
        form.ShowDialog(this);
    }

    private void SetActive(bool active)
    {
        if (SelectedId is not { } id) return;
        if (!active && !Ui.Confirm(this, $"Перемістити «{SelectedName}» до архіву? Запис зникне зі списків вибору, але історія збережеться.", "В архів", "Ні"))
            return;
        Ui.Try(this, () =>
        {
            if (_kind == DirectoryKind.Clients) Service.SetClientActive(id, active);
            else Service.SetFreelancerActive(id, active);
        });
    }

    private void DeleteSelected()
    {
        if (SelectedId is not { } id) return;
        if (!Ui.Confirm(this, $"Остаточно видалити «{SelectedName}»? Видалення можливе лише для записів без історії.", "Видалити", "Ні"))
            return;
        Ui.Try(this, () =>
        {
            if (_kind == DirectoryKind.Clients) Service.DeleteClient(id);
            else Service.DeleteFreelancer(id);
        });
    }
}
