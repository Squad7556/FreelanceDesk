using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;

namespace FreelanceDesk.UI;

/// <summary>Звіти: фінанси за період, завантаженість виконавців і стан бюджетів проєктів.</summary>
[DesignerCategory("Code")]
public sealed class ReportsPage : PageBase
{
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill, Font = Ui.BaseFont, Padding = new Point(14, 6) };
    private readonly DataGridView _financeGrid = Ui.Grid();
    private readonly DataGridView _workloadGrid = Ui.Grid();
    private readonly DataGridView _projectsGrid = Ui.Grid();
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(0, 4, 6, 0) };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(0, 4, 8, 0) };
    private readonly ComboBox _project = Ui.Combo(260);
    private readonly CheckBox _openOnly = new() { Text = "Лише відкриті проєкти", AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
    private readonly Label _financeTotals = Totals();
    private readonly Label _workloadTotals = Totals();
    private readonly Label _projectTotals = Totals();

    public ReportsPage(FreelanceService service)
        : base(service, "Звіти", "Оберіть вкладку звіту та параметри. Таблицю можна зберегти у CSV.")
    {
        _from.Value = new DateTime(service.Today.Year, service.Today.Month, 1).AddMonths(-2);
        _to.Value = service.Today;

        var export = Ui.Button("Експорт CSV", primary: true);
        Toolbar.Controls.AddRange([export,
            new Label { Text = "Період з", AutoSize = true, Margin = new Padding(0, 8, 4, 0) }, _from,
            new Label { Text = "по", AutoSize = true, Margin = new Padding(0, 8, 4, 0) }, _to, _project, _openOnly]);

        _tabs.TabPages.Add(Tab("Фінанси за період", _financeGrid, _financeTotals));
        _tabs.TabPages.Add(Tab("Завантаженість виконавців", _workloadGrid, _workloadTotals));
        _tabs.TabPages.Add(Tab("Бюджети проєктів", _projectsGrid, _projectTotals));
        Body.Controls.Add(_tabs);

        _from.ValueChanged += (_, _) => RefreshFinance();
        _to.ValueChanged += (_, _) => RefreshFinance();
        _project.SelectedIndexChanged += (_, _) => RefreshFinance();
        _openOnly.CheckedChanged += (_, _) => RefreshProjects();
        _tabs.SelectedIndexChanged += (_, _) => UpdateToolbar();
        export.Click += (_, _) =>
        {
            var (grid, name) = _tabs.SelectedIndex switch
            {
                0 => (_financeGrid, "finance_report"),
                1 => (_workloadGrid, "workload_report"),
                _ => (_projectsGrid, "projects_budget_report")
            };
            CsvExport.ExportWithDialog(this, grid, name);
        };
        _projectsGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0 || Ui.Selected<ProjectFinanceRow>(_projectsGrid) is not { } row) return;
            using var card = new ProjectCardForm(Service, row.Id);
            card.ShowDialog(this);
        };
        UpdateToolbar();
    }

    private static Label Totals() => new()
    {
        Dock = DockStyle.Bottom, Height = 34, Font = Ui.BoldFont, TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(10, 0, 0, 0), BackColor = Color.FromArgb(246, 247, 250)
    };

    private static TabPage Tab(string text, DataGridView grid, Label totals)
    {
        var page = new TabPage(text) { BackColor = Color.White };
        page.Controls.Add(grid);
        page.Controls.Add(totals);
        return page;
    }

    private void UpdateToolbar()
    {
        var finance = _tabs.SelectedIndex == 0;
        _from.Enabled = _to.Enabled = _project.Enabled = finance;
        _openOnly.Enabled = _tabs.SelectedIndex == 2;
    }

    public override void RefreshData()
    {
        var selected = (_project.SelectedItem as Choice<Guid?>)?.Value;
        _project.Items.Clear();
        _project.Items.Add(new Choice<Guid?>(null, "Усі проєкти"));
        foreach (var p in Service.Projects()) _project.Items.Add(new Choice<Guid?>(p.Id, p.Title));
        _project.SelectedItem = _project.Items.Cast<Choice<Guid?>>().FirstOrDefault(c => c.Value == selected) ?? _project.Items[0];
        RefreshFinance();
        RefreshWorkload();
        RefreshProjects();
    }

    private void RefreshFinance()
    {
        if (_project.SelectedItem is null) return;
        if (_from.Value.Date > _to.Value.Date)
        {
            _financeGrid.DataSource = null;
            _financeTotals.Text = "Початок періоду не може бути пізніше його завершення.";
            _financeTotals.ForeColor = Ui.Danger;
            return;
        }
        var rows = Service.PaymentRows(_from.Value, _to.Value, 0, PaymentStatus.Paid, ((Choice<Guid?>)_project.SelectedItem).Value);
        Ui.Bind(_financeGrid, rows, r => r.Id);
        var income = rows.Where(r => r.Amount > 0).Sum(r => r.Amount);
        var outgoing = -rows.Where(r => r.Amount < 0).Sum(r => r.Amount);
        _financeTotals.ForeColor = Color.Black;
        _financeTotals.Text = $"Оплат: {rows.Count}   •   надходження {Ui.Money(income)}   •   виплати {Ui.Money(outgoing)}   •   чистий результат {Ui.Money(income - outgoing)}";
    }

    private void RefreshWorkload()
    {
        var rows = Service.WorkloadRows();
        Ui.Bind(_workloadGrid, rows, r => r.Id);
        _workloadTotals.Text = $"Виконавців: {rows.Count}   •   залишок робіт {rows.Sum(r => r.Remaining):0.##} год   •   борг перед виконавцями {Ui.Money(rows.Sum(r => r.Owed))}";
    }

    private void RefreshProjects()
    {
        var rows = Service.ProjectFinanceRows(_openOnly.Checked);
        Ui.Bind(_projectsGrid, rows, r => r.Id);
        _projectTotals.Text = $"Проєктів: {rows.Count}   •   бюджет {Ui.Money(rows.Sum(r => r.Budget))}   •   отримано {Ui.Money(rows.Sum(r => r.Received))}   •   маржа {Ui.Money(rows.Sum(r => r.Margin))}";
    }
}
