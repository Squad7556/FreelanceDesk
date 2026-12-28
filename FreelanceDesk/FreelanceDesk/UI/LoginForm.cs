using System.ComponentModel;
using FreelanceDesk.Core;

namespace FreelanceDesk.UI;

/// <summary>Вхід менеджера за логіном і паролем.</summary>
[DesignerCategory("Code")]
public sealed class LoginForm : Form
{
    private readonly FreelanceService _service;
    private readonly TextBox _login = new() { Name = "LoginBox", Width = 300 };
    private readonly TextBox _password = new() { Name = "PasswordBox", Width = 300, UseSystemPasswordChar = true };
    private readonly Label _error = new() { AutoSize = true, ForeColor = Ui.Danger, MaximumSize = new Size(300, 0) };
    private readonly Button _enter = Ui.Button("Увійти", primary: true, width: 300);

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SessionUser? AuthenticatedUser { get; private set; }

    public LoginForm(FreelanceService service)
    {
        _service = service;
        Text = "FreelanceDesk — Вхід";
        Font = Ui.BaseFont;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(640, 400);
        BackColor = Color.White;

        var brand = new Panel { Dock = DockStyle.Left, Width = 260, BackColor = Ui.Sidebar };
        brand.Controls.Add(new Label
        {
            Text = "FreelanceDesk", Font = new Font("Segoe UI Semibold", 20f), ForeColor = Color.White,
            AutoSize = true, Location = new Point(28, 120)
        });
        brand.Controls.Add(new Label
        {
            Text = "Система керування\nфриланс-проєктами", Font = new Font("Segoe UI", 11f),
            ForeColor = Color.FromArgb(190, 200, 220), AutoSize = true, Location = new Point(30, 170)
        });

        var form = new Panel { Dock = DockStyle.Fill, Padding = new Padding(40, 60, 40, 20) };
        var y = 56;
        form.Controls.Add(new Label { Text = "Вхід менеджера", Font = Ui.SubtitleFont, AutoSize = true, Location = new Point(40, y) });
        y += 44;
        form.Controls.Add(new Label { Text = "Логін", AutoSize = true, Location = new Point(40, y) });
        _login.Location = new Point(40, y + 22);
        y += 62;
        form.Controls.Add(new Label { Text = "Пароль", AutoSize = true, Location = new Point(40, y) });
        _password.Location = new Point(40, y + 22);
        y += 66;
        _enter.Location = new Point(40, y);
        _enter.AutoSize = false;
        _error.Location = new Point(40, y + 44);
        form.Controls.AddRange([_login, _password, _enter, _error]);

        Controls.Add(form);
        Controls.Add(brand);
        AcceptButton = _enter;
        _enter.Click += (_, _) => TryLogin();
    }

    private void TryLogin()
    {
        _error.Text = "";
        if (_login.Text.Trim().Length == 0 || _password.Text.Length == 0)
        {
            _error.Text = "Введіть логін і пароль.";
            return;
        }

        var user = _service.Authenticate(_login.Text, _password.Text);
        if (user is null)
        {
            _error.Text = AuthService.FailureMessage;
            _password.Clear();
            _password.Focus();
            return;
        }

        AuthenticatedUser = user;
        DialogResult = DialogResult.OK;
        Close();
    }
}
