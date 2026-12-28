using System.Text;
using System.Text.RegularExpressions;

namespace FreelanceDesk.Validation;

/// <summary>Правила введення, спільні для форм і сервісу.</summary>
public static partial class InputRules
{
    public const int MinPasswordLength = 6;
    public const decimal MaxHourlyRate = 10_000m;
    public const int MaxActiveTasksLimit = 20;
    public const decimal MinEstimateHours = 0.5m;
    public const decimal MaxEstimateHours = 500m;
    public const decimal MinLogHours = 0.25m;
    public const decimal MaxLogHours = 24m;
    public const decimal MaxBudget = 10_000_000m;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$")]
    private static partial Regex EmailRegex();

    /// <summary>Залишає в рядку лише цифри.</summary>
    public static string DigitsOnly(string? text)
    {
        var sb = new StringBuilder();
        foreach (var ch in text ?? "")
            if (char.IsDigit(ch)) sb.Append(ch);
        return sb.ToString();
    }

    /// <summary>
    /// Телефон має містити 10–15 цифр. Плюс дозволено лише на початку,
    /// пробіли, дужки, дефіси й крапки є допустимими роздільниками.
    /// </summary>
    public static bool IsValidPhone(string? phone, out string error)
    {
        error = "";
        var text = (phone ?? "").Trim();
        if (text.Length == 0)
        {
            error = "Вкажіть номер телефону.";
            return false;
        }
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            var allowed = char.IsDigit(ch) || ch is ' ' or '(' or ')' or '-' or '.' || (ch == '+' && i == 0);
            if (!allowed)
            {
                error = "Телефон може містити лише цифри, «+» на початку та роздільники.";
                return false;
            }
        }
        var digits = DigitsOnly(text).Length;
        if (digits < 10 || digits > 15)
        {
            error = "Телефон має містити від 10 до 15 цифр, наприклад +380 67 123 45 67.";
            return false;
        }
        return true;
    }

    /// <summary>Зводить український номер до вигляду +380 XX XXX XX XX.</summary>
    public static string NormalizePhone(string phone)
    {
        var d = DigitsOnly(phone);
        if (d.Length == 10 && d.StartsWith('0')) d = "38" + d;
        if (d.Length == 12 && d.StartsWith("380"))
            return $"+{d[..3]} {d[3..5]} {d[5..8]} {d[8..10]} {d[10..]}";
        return phone.Trim().StartsWith('+') ? "+" + d : d;
    }

    /// <summary>Порівнює номери незалежно від роздільників і локального формату.</summary>
    public static bool SamePhone(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
        return DigitsOnly(NormalizePhone(a)) == DigitsOnly(NormalizePhone(b));
    }

    /// <summary>Порожня адреса допустима; непорожня має відповідати шаблону name@domain.zone.</summary>
    public static bool IsValidEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) || EmailRegex().IsMatch(email.Trim());

    public static bool SameText(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) &&
        string.Equals(a.Trim(), b?.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
