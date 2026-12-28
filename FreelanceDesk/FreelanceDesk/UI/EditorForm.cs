using System.ComponentModel;

namespace FreelanceDesk.UI;

/// <summary>
/// Базова форма редактора: поля «підпис — значення», підказка, кнопки
/// збереження та скасування, позначки помилок і попередження про незбережені зміни.
/// </summary>
[DesignerCategory("Code")]
public abstract class EditorForm : Form
{
    private readonly TableLayoutPanel _fields;
    private readonly int _fieldWidth;
    private bool _errorShown;
    protected readonly ErrorProvider Errors;
    protected readonly FormChanges Changes = new();
    protected readonly Label HintLabel;
    protected readonly Button SaveButton;
    protected readonly Button CloseButton;
    protected readonly FlowLayoutPanel ButtonsPanel;

    protected EditorForm(string title, string heading, int fieldWidth = 330)
    {
        Text = title;
        _fieldWidth = fieldWidth;
        Font = Ui.BaseFont;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Errors = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        _fields = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 6, 24, 0) };
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, fieldWidth));

        HintLabel = new Label
        {
            AutoSize = true, MaximumSize = new Size(175 + fieldWidth, 0), ForeColor = Ui.Muted,
            Margin = new Padding(0, 4, 0, 4)
        };

        SaveButton = Ui.Button("Зберегти", primary: true, width: 110);
        CloseButton = Ui.Button("Скасувати", width: 110);
        CloseButton.Click += (_, _) => Close();
        SaveButton.Click += (_, _) => SaveClicked();
        ButtonsPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill,
            Margin = new Padding(0, 10, 0, 0)
        };
        ButtonsPanel.Controls.Add(CloseButton);
        ButtonsPanel.Controls.Add(SaveButton);

        var root = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Padding = new Padding(20, 16, 20, 14) };
        root.Controls.Add(new Label { Text = heading, Font = Ui.SubtitleFont, AutoSize = true, Margin = new Padding(0, 0, 0, 8) });
        root.Controls.Add(_fields);
        root.Controls.Add(HintLabel);
        root.Controls.Add(ButtonsPanel);
        Controls.Add(root);
        AcceptButton = null;
        CancelButton = CloseButton;
    }

    /// <summary>Додає рядок «підпис — елемент» до таблиці полів.</summary>
    protected T AddRow<T>(string caption, T control) where T : Control
    {
        var row = _fields.RowCount++;
        _fields.Controls.Add(new Label
        {
            Text = caption, AutoSize = true, Margin = new Padding(0, 7, 8, 0), ForeColor = Color.FromArgb(52, 58, 64)
        }, 0, row);
        control.Margin = new Padding(0, 3, 0, 5);
        if (control is not CheckBox && control is not FlowLayoutPanel) control.Width = _fieldWidth - 20;
        _fields.Controls.Add(control, 1, row);
        TrackRecursive(control);
        return control;
    }

    private void TrackRecursive(Control control)
    {
        Changes.Track(control);
        foreach (Control child in control.Controls) TrackRecursive(child);
    }

    /// <summary>Позначає поле помилкою; повертає умову для ланцюжка перевірок.</summary>
    protected bool Check(Control control, bool condition, string message)
    {
        if (condition) return true;
        Errors.SetError(control, message);
        if (!_errorShown)
        {
            ShowHint(message, ok: false);
            _errorShown = true;
        }
        return false;
    }

    /// <summary>Підказка під полями: зелена для дозволеної дії, червона для порушення.</summary>
    protected void ShowHint(string text, bool ok)
    {
        HintLabel.Text = text;
        HintLabel.ForeColor = ok ? Ui.Success : Ui.Danger;
    }

    /// <summary>Виконує збереження; повертає true, якщо дані прийнято.</summary>
    protected abstract bool Save();

    private void SaveClicked()
    {
        Errors.Clear();
        _errorShown = false;
        bool saved;
        try
        {
            saved = Save();
        }
        catch (Exception ex)
        {
            Ui.HandleError(this, ex);
            return;
        }
        if (!saved) return;
        Changes.Accept();
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult != DialogResult.OK && Changes.IsDirty &&
            !Ui.Confirm(this, "У формі є незбережені зміни. Закрити її без збереження?", "Закрити", "Повернутися"))
            e.Cancel = true;
        base.OnFormClosing(e);
    }
}
