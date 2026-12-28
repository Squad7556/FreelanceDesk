using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;

namespace FreelanceDesk.UI;

/// <summary>Дошка завдань: чотири колонки за станами з картками завдань.</summary>
[DesignerCategory("Code")]
public sealed class TasksBoardPage : PageBase
{
    private static readonly WorkStatus[] Columns = [WorkStatus.New, WorkStatus.InProgress, WorkStatus.Review, WorkStatus.Done];

    private readonly ComboBox _project = Ui.Combo(240);
    private readonly ComboBox _freelancer = Ui.Combo(220);
    private readonly TextBox _search = Ui.SearchBox("Пошук завдання", 200);
    private readonly Dictionary<WorkStatus, FlowLayoutPanel> _lanes = [];
    private readonly Dictionary<WorkStatus, Label> _headers = [];

    public TasksBoardPage(FreelanceService service)
        : base(service, "Завдання", "Подвійне клацання відкриває завдання; права кнопка миші змінює його стан.")
    {
        var add = Ui.Button("+ Нове завдання", primary: true);
        Toolbar.Controls.AddRange([add, _project, _freelancer, _search]);
        add.Click += (_, _) =>
        {
            using var form = new TaskEditorForm(Service, projectId: (_project.SelectedItem as Choice<Guid?>)?.Value);
            form.ShowDialog(this);
        };

        var board = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = Columns.Length, BackColor = Ui.Background };
        foreach (var status in Columns)
        {
            board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / Columns.Length));
            var column = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), BackColor = Color.FromArgb(232, 236, 243) };
            var header = new Label { Dock = DockStyle.Top, Height = 34, Font = Ui.BoldFont, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };
            var lane = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
                AutoScroll = true, Padding = new Padding(8, 4, 4, 8)
            };
            lane.Resize += (_, _) => { foreach (Control c in lane.Controls) c.Width = Math.Max(160, lane.ClientSize.Width - 20); };
            column.Controls.Add(lane);
            column.Controls.Add(header);
            board.Controls.Add(column);
            _lanes[status] = lane;
            _headers[status] = header;
        }
        Body.BackColor = Ui.Background;
        Body.Controls.Add(board);

        _project.SelectedIndexChanged += (_, _) => RefreshCards();
        _freelancer.SelectedIndexChanged += (_, _) => RefreshCards();
        _search.TextChanged += (_, _) => RefreshCards();
    }

    public override void RefreshData()
    {
        var project = (_project.SelectedItem as Choice<Guid?>)?.Value;
        var freelancer = (_freelancer.SelectedItem as Choice<Guid?>)?.Value;
        _project.Items.Clear();
        _project.Items.Add(new Choice<Guid?>(null, "Усі відкриті проєкти"));
        foreach (var p in Service.Projects(openOnly: true))
            _project.Items.Add(new Choice<Guid?>(p.Id, p.Title));
        _freelancer.Items.Clear();
        _freelancer.Items.Add(new Choice<Guid?>(null, "Усі виконавці"));
        foreach (var f in Service.Freelancers())
            _freelancer.Items.Add(new Choice<Guid?>(f.Id, f.FullName));
        _project.SelectedItem = _project.Items.Cast<Choice<Guid?>>().FirstOrDefault(c => c.Value == project) ?? _project.Items[0];
        _freelancer.SelectedItem = _freelancer.Items.Cast<Choice<Guid?>>().FirstOrDefault(c => c.Value == freelancer) ?? _freelancer.Items[0];
        RefreshCards();
    }

    /// <summary>Перебудовує картки відповідно до фільтрів.</summary>
    private void RefreshCards()
    {
        if (_project.SelectedItem is null || _freelancer.SelectedItem is null) return;
        var projectId = ((Choice<Guid?>)_project.SelectedItem).Value;
        var freelancerId = ((Choice<Guid?>)_freelancer.SelectedItem).Value;
        var openProjects = Service.Projects(openOnly: true).ToDictionary(p => p.Id);
        var text = _search.Text.Trim();

        var tasks = Service.Tasks()
            .Where(t => openProjects.ContainsKey(t.ProjectId))
            .Where(t => projectId is null || t.ProjectId == projectId)
            .Where(t => freelancerId is null || t.FreelancerId == freelancerId)
            .Where(t => text.Length == 0 || t.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase))
            .OrderByDescending(t => t.Priority).ThenBy(t => t.Deadline)
            .ToList();

        foreach (var status in Columns)
        {
            var lane = _lanes[status];
            lane.SuspendLayout();
            lane.Controls.Clear();
            var inLane = tasks.Where(t => t.Status == status).ToList();
            foreach (var task in inLane)
                lane.Controls.Add(BuildCard(task, openProjects[task.ProjectId]));
            _headers[status].Text = $"{status.Name()}  ({inLane.Count})";
            lane.ResumeLayout();
        }
    }

    private Control BuildCard(ProjectTask task, Project project)
    {
        var lane = _lanes[task.Status];
        var accent = task.Priority switch
        {
            TaskPriority.Critical => Ui.Danger,
            TaskPriority.High => Ui.Warning,
            TaskPriority.Low => Ui.Muted,
            _ => Ui.Primary
        };
        var overdue = task.IsOverdue(Service.Today);
        var card = new Panel
        {
            Width = Math.Max(160, lane.ClientSize.Width - 20), Height = 96, BackColor = overdue ? Color.FromArgb(253, 238, 238) : Color.White,
            Margin = new Padding(0, 0, 0, 8), Cursor = Cursors.Hand, Tag = task.Id
        };
        card.Paint += (_, e) => { using var b = new SolidBrush(accent); e.Graphics.FillRectangle(b, 0, 0, 4, card.Height); };
        var anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        var title = new Label { Text = task.Title, Font = Ui.BoldFont, AutoEllipsis = true, Location = new Point(12, 8), Size = new Size(card.Width - 20, 20), Anchor = anchor };
        Label Line(string text, int y) => new()
        {
            Text = text, ForeColor = overdue ? Ui.Danger : Ui.Muted, Font = Ui.SmallFont, AutoEllipsis = true,
            Location = new Point(12, y), Size = new Size(card.Width - 20, 18), Anchor = anchor
        };
        var projectLine = Line(project.Title, 30);
        var freelancerLine = Line(Service.FreelancerName(task.FreelancerId), 49);
        var deadlineLine = Line($"До {Ui.Date(task.Deadline)} • {task.LoggedHours:0.#}/{task.EstimateHours:0.#} год" + (overdue ? " • прострочено" : ""), 68);
        card.Controls.AddRange([title, projectLine, freelancerLine, deadlineLine]);

        var menu = new ContextMenuStrip();
        foreach (var next in StatusRules.Next(task.Status))
            menu.Items.Add($"Перевести в стан «{next.Name()}»", null, (_, _) => ChangeStatus(task.Id, next));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Відкрити завдання…", null, (_, _) => Open(task.Id));

        foreach (Control c in new Control[] { card, title, projectLine, freelancerLine, deadlineLine })
        {
            c.DoubleClick += (_, _) => Open(task.Id);
            c.ContextMenuStrip = menu;
        }
        return card;
    }

    private void Open(Guid taskId)
    {
        using var form = new TaskEditorForm(Service, taskId);
        form.ShowDialog(this);
        RefreshCards();
    }

    private void ChangeStatus(Guid taskId, WorkStatus next)
    {
        if (next == WorkStatus.Cancelled && !Ui.Confirm(this, "Скасувати завдання?", "Скасувати завдання", "Ні")) return;
        Ui.Try(this, () => Service.ChangeTaskStatus(taskId, next));
    }
}
