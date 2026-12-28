using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;

namespace FreelanceDesk.UI;

/// <summary>Базова робоча сторінка: заголовок, підказка, панель інструментів і вміст.</summary>
[DesignerCategory("Code")]
public abstract class PageBase : UserControl, IRefreshable
{
    protected readonly FreelanceService Service;
    protected readonly FlowLayoutPanel Toolbar = Ui.Toolbar();
    protected readonly Panel Body = new() { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };

    protected PageBase(FreelanceService service, string title, string hint)
    {
        Service = service;
        Font = Ui.BaseFont;
        BackColor = Ui.Background;
        var header = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        header.Controls.Add(Ui.Title(title));
        header.Controls.Add(Ui.Hint(hint));
        Controls.Add(Body);
        Controls.Add(Toolbar);
        Controls.Add(header);
    }

    public abstract void RefreshData();

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        RefreshData();
    }
}

/// <summary>Сторінка «Огляд»: показники та найближчі дедлайни.</summary>
[DesignerCategory("Code")]
public sealed class DashboardPage : PageBase
{
    private readonly Action<string> _navigate;
    private readonly FlowLayoutPanel _cards = new() { Dock = DockStyle.Top, Height = 116, WrapContents = false, BackColor = Ui.Background };
    private readonly DataGridView _deadlines = Ui.Grid();
    private readonly CheckBox _overdueOnly = new() { Text = "Лише прострочені", AutoSize = true, Margin = new Padding(0, 8, 12, 0) };

    public DashboardPage(FreelanceService service, Action<string> navigate)
        : base(service, "Огляд", "Поточний стан проєктів, завдань і розрахунків.")
    {
        _navigate = navigate;
        Toolbar.Controls.Add(new Label { Text = "Найближчі дедлайни (14 днів) і прострочені завдання", Font = Ui.SubtitleFont, AutoSize = true, Margin = new Padding(0, 6, 16, 0) });
        Toolbar.Controls.Add(_overdueOnly);
        _overdueOnly.CheckedChanged += (_, _) => RefreshData();
        Body.Controls.Add(_deadlines);
        Controls.Add(_cards);
        _cards.BringToFront();
        Controls.SetChildIndex(_cards, 2);
        _deadlines.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) OpenTask(); };
        _deadlines.CellFormatting += FormatDeadline;
    }

    public override void RefreshData()
    {
        var s = Service.Dashboard();
        _cards.Controls.Clear();
        _cards.Controls.Add(Card("Активні проєкти", s.ActiveProjects.ToString(), Ui.Primary, "Проєкти"));
        _cards.Controls.Add(Card("Завдання в роботі", s.TasksInWork.ToString(), Ui.Success, "Завдання"));
        _cards.Controls.Add(Card("Прострочені завдання", s.OverdueTasks.ToString(), s.OverdueTasks > 0 ? Ui.Danger : Ui.Muted, "Завдання"));
        _cards.Controls.Add(Card("Надходження за місяць", Ui.Money(s.IncomeThisMonth), Ui.Primary, "Оплати"));
        _cards.Controls.Add(Card("Борг перед виконавцями", Ui.Money(s.FreelancerDebt), Ui.Warning, "Звіти"));

        var rows = Service.UpcomingDeadlines(14);
        if (_overdueOnly.Checked) rows = rows.Where(r => r.DaysLeft < 0).ToList();
        Ui.Bind(_deadlines, rows, r => r.Id);
    }

    private Control Card(string caption, string value, Color accent, string page)
    {
        var card = new Panel { Width = 188, Height = 96, BackColor = Color.White, Margin = new Padding(0, 0, 12, 12), Cursor = Cursors.Hand };
        card.Paint += (_, e) => { using var brush = new SolidBrush(accent); e.Graphics.FillRectangle(brush, 0, 0, 5, card.Height); };
        var valueLabel = new Label { Text = value, Font = new Font("Segoe UI Semibold", 15f), ForeColor = accent, AutoSize = true, Location = new Point(16, 14) };
        var captionLabel = new Label { Text = caption, ForeColor = Ui.Muted, AutoSize = true, Location = new Point(18, 60) };
        card.Controls.AddRange([valueLabel, captionLabel]);
        foreach (Control c in new Control[] { card, valueLabel, captionLabel })
            c.Click += (_, _) => _navigate(page);
        return card;
    }

    private void FormatDeadline(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _deadlines.Rows[e.RowIndex].DataBoundItem is not DeadlineRow row) return;
        if (row.DaysLeft < 0) e.CellStyle!.ForeColor = Ui.Danger;
        else if (row.DaysLeft <= 2) e.CellStyle!.ForeColor = Ui.Warning;
    }

    private void OpenTask()
    {
        if (Ui.Selected<DeadlineRow>(_deadlines) is not { } row) return;
        using var form = new TaskEditorForm(Service, row.Id);
        form.ShowDialog(this);
    }
}

/// <summary>Сторінка «Проєкти»: пошук, фільтр за станом і перехід до картки.</summary>
[DesignerCategory("Code")]
public sealed class ProjectsPage : PageBase
{
    private readonly TextBox _search = Ui.SearchBox("Назва проєкту або клієнт");
    private readonly ComboBox _status = Ui.Combo(170);
    private readonly DataGridView _grid = Ui.Grid();

    public ProjectsPage(FreelanceService service)
        : base(service, "Проєкти", "Подвійне клацання відкриває картку проєкту із завданнями та оплатами.")
    {
        _status.Items.Add(new Choice<ProjectStatus?>(null, "Усі стани"));
        foreach (var s in Enum.GetValues<ProjectStatus>())
            _status.Items.Add(new Choice<ProjectStatus?>(s, s.Name()));
        _status.SelectedIndex = 0;

        var add = Ui.Button("+ Новий проєкт", primary: true);
        var open = Ui.Button("Відкрити картку");
        var delete = Ui.Button("Видалити чернетку");
        var export = Ui.Button("Експорт CSV");
        Toolbar.Controls.AddRange([add, open, delete, export, _search, _status]);
        Body.Controls.Add(_grid);

        _search.TextChanged += (_, _) => RefreshData();
        _status.SelectedIndexChanged += (_, _) => RefreshData();
        add.Click += (_, _) => AddProject();
        open.Click += (_, _) => OpenSelected();
        delete.Click += (_, _) => DeleteSelected();
        export.Click += (_, _) => CsvExport.ExportWithDialog(this, _grid, "projects");
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) OpenSelected(); };
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Rows[e.RowIndex].DataBoundItem is ProjectRow row &&
                row.Deadline < Service.Today && row.Status is "Активний" or "Призупинено" or "Чернетка")
                e.CellStyle!.ForeColor = Ui.Danger;
        };
    }

    public override void RefreshData() =>
        Ui.Bind(_grid, Service.ProjectRows(_search.Text, ((Choice<ProjectStatus?>)_status.SelectedItem!).Value), r => r.Id);

    private void AddProject()
    {
        using var form = new ProjectEditorForm(Service);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            using var card = new ProjectCardForm(Service, form.SavedId);
            card.ShowDialog(this);
        }
    }

    private void OpenSelected()
    {
        if (Ui.Selected<ProjectRow>(_grid) is not { } row) return;
        using var card = new ProjectCardForm(Service, row.Id);
        card.ShowDialog(this);
    }

    private void DeleteSelected()
    {
        if (Ui.Selected<ProjectRow>(_grid) is not { } row) return;
        if (Ui.Confirm(this, $"Видалити проєкт «{row.Title}»? Дію не можна скасувати.", "Видалити", "Ні"))
            Ui.Try(this, () => Service.DeleteProject(row.Id));
    }
}
