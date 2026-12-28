using System.ComponentModel;
using FreelanceDesk.Core;

namespace FreelanceDesk.UI;

/// <summary>Головне вікно: бічна навігація, верхня панель сеансу та робоча сторінка.</summary>
[DesignerCategory("Code")]
public sealed class MainForm : Form
{
    private readonly FreelanceService _service;
    private readonly SessionUser _user;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Ui.Background, Padding = new Padding(24, 18, 24, 18) };
    private readonly Dictionary<string, Control> _pages = [];
    private readonly Dictionary<string, Button> _navButtons = [];
    private readonly Label _userInfo = new() { AutoSize = true, ForeColor = Ui.Muted, Location = new Point(24, 36) };
    private string _currentPage = "";

    /// <summary>Ознака виходу з облікового запису (а не закриття застосунку).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool LoggedOut { get; private set; }

    public MainForm(FreelanceService service, SessionUser user)
    {
        _service = service;
        _user = user;
        Text = "FreelanceDesk — Система керування фриланс-проєктами";
        Font = Ui.BaseFont;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1280, 780);
        MinimumSize = new Size(1100, 680);
        BackColor = Ui.Background;

        Controls.Add(_content);
        Controls.Add(BuildTopBar());
        Controls.Add(BuildSidebar());

        _service.DataChanged += OnDataChanged;
        FormClosed += (_, _) => _service.DataChanged -= OnDataChanged;
        ShowPage("Огляд");
    }

    private Panel BuildSidebar()
    {
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = Ui.Sidebar };
        sidebar.Controls.Add(new Label
        {
            Text = "FreelanceDesk", Font = new Font("Segoe UI Semibold", 16f), ForeColor = Color.White,
            AutoSize = true, Location = new Point(20, 22)
        });
        var y = 84;
        foreach (var name in new[] { "Огляд", "Проєкти", "Завдання", "Оплати", "Клієнти", "Виконавці", "Звіти" })
        {
            var button = new Button
            {
                Text = "   " + name, TextAlign = ContentAlignment.MiddleLeft, FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Ui.Sidebar, Font = new Font("Segoe UI", 10.5f),
                Size = new Size(196, 40), Location = new Point(12, y), Cursor = Cursors.Hand, Tag = name
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(44, 56, 80);
            button.Click += (_, _) => ShowPage(name);
            _navButtons[name] = button;
            sidebar.Controls.Add(button);
            y += 46;
        }
        return sidebar;
    }

    private Panel BuildTopBar()
    {
        var top = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = Color.White };
        top.Controls.Add(new Label { Text = _user.DisplayName, Font = Ui.SubtitleFont, AutoSize = true, Location = new Point(24, 12) });
        top.Controls.Add(_userInfo);
        UpdateUserInfo();

        var logout = Ui.Button("Вийти", width: 100);
        var password = Ui.Button("Змінити пароль", width: 140);
        logout.Anchor = password.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        top.Controls.AddRange([password, logout]);
        top.Resize += (_, _) =>
        {
            logout.Location = new Point(top.Width - 124, 17);
            password.Location = new Point(top.Width - 274, 17);
        };
        password.Click += (_, _) =>
        {
            using var form = new ChangePasswordForm(_service, _user);
            form.ShowDialog(this);
        };
        logout.Click += (_, _) =>
        {
            if (!Ui.Confirm(this, "Вийти з облікового запису?", "Вийти", "Скасувати")) return;
            LoggedOut = true;
            Close();
        };
        return top;
    }

    private void UpdateUserInfo()
    {
        var stats = _service.Dashboard();
        _userInfo.Text = $"{_service.Today.ToString("dddd, dd MMMM yyyy", Ui.Culture)}  •  Активних проєктів: {stats.ActiveProjects}";
    }

    /// <summary>Перемикає робочу сторінку, створюючи її під час першого відкриття.</summary>
    public void ShowPage(string name)
    {
        if (!_pages.TryGetValue(name, out var page))
        {
            page = name switch
            {
                "Огляд" => new DashboardPage(_service, ShowPage),
                "Проєкти" => new ProjectsPage(_service),
                "Завдання" => new TasksBoardPage(_service),
                "Оплати" => new PaymentsPage(_service),
                "Клієнти" => new DirectoryPage(_service, DirectoryKind.Clients),
                "Виконавці" => new DirectoryPage(_service, DirectoryKind.Freelancers),
                "Звіти" => new ReportsPage(_service),
                _ => throw new ArgumentOutOfRangeException(nameof(name))
            };
            page.Dock = DockStyle.Fill;
            _pages[name] = page;
        }
        else if (page is IRefreshable refreshable)
        {
            refreshable.RefreshData();
        }

        _content.Controls.Clear();
        _content.Controls.Add(page);
        _currentPage = name;
        foreach (var (key, button) in _navButtons)
            button.BackColor = key == name ? Ui.SidebarActive : Ui.Sidebar;
    }

    /// <summary>Після збереження змін оновлює активну сторінку в потоці інтерфейсу.</summary>
    private void OnDataChanged(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            BeginInvoke(() => OnDataChanged(sender, e));
            return;
        }
        UpdateUserInfo();
        if (_pages.TryGetValue(_currentPage, out var page) && page is IRefreshable refreshable)
            refreshable.RefreshData();
    }
}
