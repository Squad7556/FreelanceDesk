using System.ComponentModel;
using System.Globalization;
using FreelanceDesk.Validation;

namespace FreelanceDesk.UI;

/// <summary>Сторінка головного вікна, яка вміє перечитати дані після змін.</summary>
public interface IRefreshable
{
    void RefreshData();
}

/// <summary>Спільні кольори, шрифти, елементи та повідомлення інтерфейсу.</summary>
public static class Ui
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("uk-UA");

    public static readonly Color Sidebar = Color.FromArgb(28, 37, 54);
    public static readonly Color SidebarActive = Color.FromArgb(52, 92, 160);
    public static readonly Color Primary = Color.FromArgb(52, 92, 160);
    public static readonly Color Success = Color.FromArgb(46, 140, 87);
    public static readonly Color Warning = Color.FromArgb(214, 140, 30);
    public static readonly Color Danger = Color.FromArgb(196, 58, 58);
    public static readonly Color Muted = Color.FromArgb(105, 116, 134);
    public static readonly Color Background = Color.FromArgb(242, 244, 248);
    public static readonly Color Border = Color.FromArgb(214, 220, 229);

    public static readonly Font BaseFont = new("Segoe UI", 9.75f);
    public static readonly Font BoldFont = new("Segoe UI Semibold", 9.75f);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 18f);
    public static readonly Font SubtitleFont = new("Segoe UI Semibold", 11.5f);
    public static readonly Font SmallFont = new("Segoe UI", 8.75f);

    public static string Money(decimal value) => value.ToString("N2", Culture) + " грн";
    public static string Date(DateTime value) => value.ToString("dd.MM.yyyy", Culture);

    // ---------- Елементи ----------

    public static Button Button(string text, bool primary = false, int width = 0)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = width == 0,
            Width = width == 0 ? 75 : width,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Primary : Color.White,
            ForeColor = primary ? Color.White : Color.FromArgb(33, 37, 41),
            Font = primary ? BoldFont : BaseFont,
            Padding = new Padding(8, 0, 8, 0),
            Margin = new Padding(0, 0, 8, 0),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderColor = primary ? Primary : Border;
        return button;
    }

    public static Label Title(string text) => new()
    {
        Text = text, Font = TitleFont, AutoSize = true, ForeColor = Color.FromArgb(25, 32, 45),
        Margin = new Padding(0, 0, 0, 2)
    };

    public static Label Hint(string text) => new()
    {
        Text = text, Font = BaseFont, AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 0, 0, 8)
    };

    /// <summary>Горизонтальна панель інструментів сторінки.</summary>
    public static FlowLayoutPanel Toolbar() => new()
    {
        Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(0, 4, 0, 8),
        BackColor = Color.Transparent
    };

    public static TextBox SearchBox(string placeholder, int width = 260) => new()
    {
        PlaceholderText = placeholder, Width = width, Margin = new Padding(0, 4, 8, 0), Font = BaseFont
    };

    public static ComboBox Combo(int width = 180) => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, Width = width, Margin = new Padding(0, 4, 8, 0), Font = BaseFont
    };

    /// <summary>Налаштовує таблицю: лише читання, виділення рядка, формати дат і грошей.</summary>
    public static DataGridView Grid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Border,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 34,
            Font = BaseFont
        };
        grid.RowTemplate.Height = 30;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232, 236, 243);
        grid.ColumnHeadersDefaultCellStyle.Font = BoldFont;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 236, 243);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 228, 250);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        grid.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
        grid.DataBindingComplete += (_, _) => FormatColumns(grid);
        return grid;
    }

    private static void FormatColumns(DataGridView grid)
    {
        foreach (DataGridViewColumn column in grid.Columns)
        {
            if (column.ValueType == typeof(DateTime))
                column.DefaultCellStyle.Format = "dd.MM.yyyy";
            else if (column.ValueType == typeof(decimal))
            {
                column.DefaultCellStyle.Format = "N2";
                column.DefaultCellStyle.FormatProvider = Culture;
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            column.SortMode = DataGridViewColumnSortMode.Automatic;
        }
    }

    /// <summary>Прив’язує рядки до таблиці зі збереженням виділення за ідентифікатором.</summary>
    public static void Bind<T>(DataGridView grid, IList<T> rows, Func<T, Guid> idOf) where T : class
    {
        var selected = SelectedId(grid, idOf);
        grid.DataSource = new SortableBindingList<T>(rows);
        if (selected is null) return;
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.DataBoundItem is T item && idOf(item) == selected)
            {
                row.Selected = true;
                grid.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                break;
            }
        }
    }

    public static T? Selected<T>(DataGridView grid) where T : class => grid.CurrentRow?.DataBoundItem as T;

    private static Guid? SelectedId<T>(DataGridView grid, Func<T, Guid> idOf) where T : class =>
        Selected<T>(grid) is { } item ? idOf(item) : null;

    // ---------- Повідомлення ----------

    public static void Info(IWin32Window? owner, string text) =>
        MessageDialog.Show(owner, text, "FreelanceDesk", MessageKind.Info);

    public static void Warn(IWin32Window? owner, string text) =>
        MessageDialog.Show(owner, text, "Перевірте дані", MessageKind.Warning);

    public static void Error(IWin32Window? owner, string text) =>
        MessageDialog.Show(owner, text, "Помилка", MessageKind.Error);

    public static bool Confirm(IWin32Window? owner, string text, string yes = "Так", string no = "Ні") =>
        MessageDialog.Show(owner, text, "Підтвердження", MessageKind.Question, yes, no) == DialogResult.Yes;

    /// <summary>Показує порушення правила як попередження, а непередбачену помилку записує в журнал.</summary>
    public static void HandleError(IWin32Window? owner, Exception ex)
    {
        if (ex is DomainException)
        {
            Warn(owner, ex.Message);
            return;
        }
        ApplicationErrors.Log(ex);
        Error(owner, "Не вдалося виконати дію. " + ex.Message + Environment.NewLine +
                     "Подробиці записано до журналу помилок.");
    }

    /// <summary>Виконує дію з показом помилки; повертає true, якщо дію виконано.</summary>
    public static bool Try(IWin32Window? owner, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex)
        {
            HandleError(owner, ex);
            return false;
        }
    }
}

/// <summary>Список для DataGridView із підтримкою сортування за заголовком стовпця.</summary>
public sealed class SortableBindingList<T> : BindingList<T>
{
    private bool _sorted;
    private ListSortDirection _direction;
    private PropertyDescriptor? _property;

    public SortableBindingList(IList<T> items) : base(new List<T>(items)) { }

    protected override bool SupportsSortingCore => true;
    protected override bool IsSortedCore => _sorted;
    protected override ListSortDirection SortDirectionCore => _direction;
    protected override PropertyDescriptor? SortPropertyCore => _property;

    protected override void ApplySortCore(PropertyDescriptor prop, ListSortDirection direction)
    {
        var items = (List<T>)Items;
        var comparer = Comparer<object?>.Default;
        items.Sort((a, b) =>
        {
            var result = comparer.Compare(prop.GetValue(a), prop.GetValue(b));
            return direction == ListSortDirection.Ascending ? result : -result;
        });
        _property = prop;
        _direction = direction;
        _sorted = true;
        OnListChanged(new ListChangedEventArgs(ListChangedType.Reset, -1));
    }

    protected override void RemoveSortCore()
    {
        _sorted = false;
        _property = null;
    }
}
