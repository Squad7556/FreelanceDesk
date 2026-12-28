using System.ComponentModel;
using FreelanceDesk.Core;
using FreelanceDesk.Models;

namespace FreelanceDesk.UI;

/// <summary>Картка проєкту: реквізити, фінансовий стан, завдання, оплати й команди.</summary>
[DesignerCategory("Code")]
public sealed class ProjectCardForm : Form
{
    private readonly FreelanceService _service;
    private readonly Guid _projectId;
    private readonly Label _title = new() { Font = Ui.TitleFont, AutoSize = true, Location = new Point(20, 12) };
    private readonly Label _subtitle = new() { AutoSize = true, ForeColor = Ui.Muted, Location = new Point(22, 54) };
    private readonly Label _status = new() { AutoSize = true, Font = Ui.BoldFont, ForeColor = Color.White, Padding = new Padding(8, 3, 8, 3) };
    private readonly FlowLayoutPanel _stats = new() { Dock = DockStyle.Top, Height = 78, Padding = new Padding(16, 6, 0, 0), BackColor = Color.White, WrapContents = false };
    private readonly ProgressBar _progress = new() { Width = 200, Height = 14, Margin = new Padding(0, 4, 0, 0) };
    private readonly DataGridView _tasks = Ui.Grid();
    private readonly DataGridView _payments = Ui.Grid();
    private readonly TextBox _description = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font("Segoe UI", 10.5f) };
    private readonly Button _edit = Ui.Button("Редагувати");
    private readonly Button _changeStatus = Ui.Button("Змінити стан ▾");
    private readonly Button _addTask = Ui.Button("+ Завдання", primary: true);
    private readonly Button _addIncome = Ui.Button("+ Оплата клієнта");
    private readonly Button _addPayout = Ui.Button("+ Виплата");
    private readonly Button _act = Ui.Button("Акт виконаних робіт (DOCX)");

    public ProjectCardForm(FreelanceService service, Guid projectId)
    {
        _service = service;
        _projectId = projectId;
        Text = "FreelanceDesk — Картка проєкту";
        Font = Ui.BaseFont;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1080, 720);
        MinimumSize = new Size(900, 600);
        BackColor = Ui.Background;
        ShowInTaskbar = false;

        var header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Color.White };
        header.Controls.AddRange([_title, _subtitle, _status]);
        _title.SizeChanged += (_, _) => _status.Location = new Point(_title.Right + 12, 22);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(16, 10, 0, 8), BackColor = Ui.Background };
        var close = Ui.Button("Закрити");
        close.Click += (_, _) => Close();
        toolbar.Controls.AddRange([_addTask, _addIncome, _addPayout, _edit, _changeStatus, _act, close]);

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
        tabs.TabPages.Add(new TabPage("Завдання") { Controls = { _tasks } });
        tabs.TabPages.Add(new TabPage("Оплати") { Controls = { _payments } });
        tabs.TabPages.Add(new TabPage("Опис проєкту") { Controls = { _description }, Padding = new Padding(12) });
        var tabsHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 16, 16) };
        tabsHost.Controls.Add(tabs);

        Controls.Add(tabsHost);
        Controls.Add(toolbar);
        Controls.Add(_stats);
        Controls.Add(header);

        _edit.Click += (_, _) => { using var f = new ProjectEditorForm(_service, _projectId); f.ShowDialog(this); };
        _addTask.Click += (_, _) => { using var f = new TaskEditorForm(_service, projectId: _projectId); f.ShowDialog(this); };
        _addIncome.Click += (_, _) => { using var f = new PaymentEditorForm(_service, true, _projectId); f.ShowDialog(this); };
        _addPayout.Click += (_, _) => { using var f = new PaymentEditorForm(_service, false, _projectId); f.ShowDialog(this); };
        _changeStatus.Click += (_, _) => ShowStatusMenu();
        _act.Click += (_, _) => ExportAct();
        _tasks.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0 || Ui.Selected<TaskRow>(_tasks) is not { } row) return;
            using var f = new TaskEditorForm(_service, row.Id);
            f.ShowDialog(this);
        };

        _service.DataChanged += OnDataChanged;
        FormClosed += (_, _) => _service.DataChanged -= OnDataChanged;
        LoadData();
    }

    private void OnDataChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed) LoadData();
    }

    private void LoadData()
    {
        var project = _service.GetProject(_projectId);
        var finance = _service.ProjectFinance(_projectId);

        _title.Text = project.Title;
        _subtitle.Text = $"Клієнт: {_service.ClientName(project.ClientId)}   •   {Ui.Date(project.StartDate)} – {Ui.Date(project.Deadline)}" +
                         (project.IsOverdue(_service.Today) ? "   •   дедлайн минув" :
                          project.IsOpen ? $"   •   залишилось днів: {project.DaysLeft(_service.Today)}" : "") +
                         (project.CloseReason.Length > 0 ? $"   •   причина: {project.CloseReason}" : "");
        _status.Text = project.Status.Name();
        _status.BackColor = project.Status switch
        {
            ProjectStatus.Active => Ui.Success,
            ProjectStatus.OnHold => Ui.Warning,
            ProjectStatus.Completed => Ui.Primary,
            ProjectStatus.Cancelled => Ui.Danger,
            _ => Ui.Muted
        };
        _status.Location = new Point(_title.Right + 12, 22);

        _stats.Controls.Clear();
        _stats.Controls.Add(Stat("Бюджет", Ui.Money(finance.Budget)));
        _stats.Controls.Add(Stat("Отримано", Ui.Money(finance.Received)));
        _stats.Controls.Add(Stat("Очікується", Ui.Money(finance.PendingIncoming)));
        _stats.Controls.Add(Stat("Вартість робіт", Ui.Money(finance.LaborCost)));
        _stats.Controls.Add(Stat("Виплачено", Ui.Money(finance.PaidOut)));
        _stats.Controls.Add(Stat("Борг виконавцям", Ui.Money(finance.FreelancerDebt)));
        var progressBox = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Margin = new Padding(6, 0, 0, 0) };
        _progress.Value = (int)Math.Clamp(finance.ProgressPercent, 0, 100);
        progressBox.Controls.Add(new Label { Text = $"Прогрес: {finance.ProgressPercent:0.#} %", AutoSize = true, ForeColor = Ui.Muted });
        progressBox.Controls.Add(_progress);
        _stats.Controls.Add(progressBox);

        Ui.Bind(_tasks, _service.TaskRows(_projectId), r => r.Id);
        Ui.Bind(_payments, _service.PaymentRows(null, null, 0, null, _projectId), r => r.Id);
        _description.Text = project.Description.Length > 0 ? project.Description : "Опис не заповнено.";

        _edit.Enabled = _addTask.Enabled = project.IsOpen;
        _addIncome.Enabled = project.Status != ProjectStatus.Cancelled;
        _addPayout.Enabled = _service.ProjectFreelancers(_projectId).Count > 0;
        _changeStatus.Enabled = StatusRules.Next(project.Status).Count > 0;
    }

    private static Control Stat(string caption, string value)
    {
        var box = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Margin = new Padding(0, 0, 22, 0) };
        box.Controls.Add(new Label { Text = caption, AutoSize = true, ForeColor = Ui.Muted });
        box.Controls.Add(new Label { Text = value, AutoSize = true, Font = Ui.SubtitleFont });
        return box;
    }

    private void ShowStatusMenu()
    {
        var project = _service.GetProject(_projectId);
        var menu = new ContextMenuStrip();
        foreach (var next in StatusRules.Next(project.Status))
        {
            var text = next switch
            {
                ProjectStatus.Active when project.Status == ProjectStatus.OnHold => "Відновити роботу",
                ProjectStatus.Active => "Активувати проєкт",
                ProjectStatus.OnHold => "Призупинити",
                ProjectStatus.Completed => "Завершити проєкт",
                ProjectStatus.Cancelled => "Скасувати проєкт…",
                _ => next.Name()
            };
            menu.Items.Add(text, null, (_, _) => ChangeStatus(next));
        }
        menu.Show(_changeStatus, new Point(0, _changeStatus.Height));
    }

    private void ChangeStatus(ProjectStatus next)
    {
        var reason = "";
        if (next == ProjectStatus.Cancelled)
        {
            var answer = InputDialog.AskText(this, "Скасування проєкту",
                "Вкажіть причину скасування. Активні завдання й очікувані оплати також буде скасовано.");
            if (answer is null) return;
            reason = answer;
        }
        else if (next == ProjectStatus.Completed &&
                 !Ui.Confirm(this, "Завершити проєкт? Після завершення змінювати його завдання буде неможливо.", "Завершити", "Ні"))
        {
            return;
        }
        Ui.Try(this, () => _service.ChangeProjectStatus(_projectId, next, reason));
    }

    private void ExportAct()
    {
        var project = _service.GetProject(_projectId);
        using var dialog = new SaveFileDialog
        {
            Filter = "Документ Word|*.docx",
            FileName = $"Акт_{string.Concat(project.Title.Split(Path.GetInvalidFileNameChars()))}_{_service.Today:yyyyMMdd}.docx"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (Ui.Try(this, () => ActWordExporter.Export(_service, _projectId, dialog.FileName)))
            Ui.Info(this, $"Акт виконаних робіт збережено:{Environment.NewLine}{dialog.FileName}");
    }
}
