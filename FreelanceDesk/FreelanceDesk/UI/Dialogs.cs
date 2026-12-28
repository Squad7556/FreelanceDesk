using System.ComponentModel;

namespace FreelanceDesk.UI;

public enum MessageKind { Info, Warning, Error, Question }

/// <summary>Діалог повідомлення в єдиному стилі застосунку.</summary>
[DesignerCategory("Code")]
public sealed class MessageDialog : Form
{
    public MessageDialog(string text, string title, MessageKind kind, string ok = "OK", string? cancel = null)
    {
        Text = title;
        Font = Ui.BaseFont;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var icon = kind switch
        {
            MessageKind.Warning => SystemIcons.Warning,
            MessageKind.Error => SystemIcons.Error,
            MessageKind.Question => SystemIcons.Question,
            _ => SystemIcons.Information
        };

        var layout = new TableLayoutPanel
        {
            ColumnCount = 2, AutoSize = true, Padding = new Padding(18, 18, 18, 10), Dock = DockStyle.Fill
        };
        layout.Controls.Add(new PictureBox { Image = icon.ToBitmap(), Size = new Size(32, 32), Margin = new Padding(0, 0, 14, 0) }, 0, 0);
        layout.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(420, 0), Margin = new Padding(0, 6, 0, 14) }, 1, 0);

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill,
            Padding = new Padding(10, 8, 10, 10), BackColor = Color.FromArgb(246, 247, 250)
        };
        var okButton = Ui.Button(ok, primary: true);
        okButton.MinimumSize = new Size(90, 32);
        okButton.DialogResult = cancel is null ? DialogResult.OK : DialogResult.Yes;
        buttons.Controls.Add(okButton);
        AcceptButton = okButton;
        if (cancel is not null)
        {
            var cancelButton = Ui.Button(cancel);
            cancelButton.MinimumSize = new Size(90, 32);
            cancelButton.DialogResult = DialogResult.No;
            buttons.Controls.Add(cancelButton);
            CancelButton = cancelButton;
        }

        var root = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill };
        root.Controls.Add(layout, 0, 0);
        root.Controls.Add(buttons, 0, 1);
        Controls.Add(root);
        MinimumSize = new Size(360, 0);
    }

    /// <summary>
    /// Точка підключення для автоматизованої перевірки: якщо задано, діалог
    /// передається обробнику замість модального показу.
    /// </summary>
    public static Func<MessageDialog, IWin32Window?, DialogResult>? Interceptor;

    public static DialogResult Show(IWin32Window? owner, string text, string title, MessageKind kind,
        string ok = "OK", string? cancel = null)
    {
        using var dialog = new MessageDialog(text, title, kind, ok, cancel);
        if (owner is null) dialog.StartPosition = FormStartPosition.CenterScreen;
        return Interceptor is { } intercept ? intercept(dialog, owner) : dialog.ShowDialog(owner);
    }
}

/// <summary>Короткий діалог введення тексту або числа.</summary>
[DesignerCategory("Code")]
public sealed class InputDialog : Form
{
    private readonly Control _input;

    private InputDialog(string title, string prompt, Control input)
    {
        Text = title;
        Font = Ui.BaseFont;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        ClientSize = new Size(400, 150);
        _input = input;

        var label = new Label { Text = prompt, AutoSize = true, MaximumSize = new Size(360, 0), Location = new Point(18, 16) };
        input.Location = new Point(18, 48);
        input.Width = 364;
        var ok = Ui.Button("Зберегти", primary: true, width: 100);
        ok.DialogResult = DialogResult.OK;
        ok.Location = new Point(174, 100);
        var cancel = Ui.Button("Скасувати", width: 100);
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Location = new Point(282, 100);
        Controls.AddRange([label, input, ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public static string? AskText(IWin32Window owner, string title, string prompt, string initial = "")
    {
        using var dialog = new InputDialog(title, prompt, new TextBox { Text = initial, Name = "InputText" });
        return dialog.ShowDialog(owner) == DialogResult.OK ? ((TextBox)dialog._input).Text.Trim() : null;
    }

    public static decimal? AskNumber(IWin32Window owner, string title, string prompt,
        decimal min, decimal max, decimal increment, decimal value)
    {
        var box = new NumericUpDown
        {
            Name = "InputNumber", Minimum = min, Maximum = max, Increment = increment, DecimalPlaces = 2, Value = value
        };
        using var dialog = new InputDialog(title, prompt, box);
        return dialog.ShowDialog(owner) == DialogResult.OK ? box.Value : null;
    }
}
