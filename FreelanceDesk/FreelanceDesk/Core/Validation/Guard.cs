namespace FreelanceDesk.Validation;

/// <summary>Порушення бізнес-правила, причину якого показують користувачу.</summary>
public sealed class DomainException(string message) : Exception(message);

/// <summary>Перевірки значень, що присвоюються властивостям моделей.</summary>
public static class Guard
{
    public static string Required(string? value, string field)
    {
        var text = (value ?? "").Trim();
        if (text.Length == 0)
            throw new DomainException($"Поле «{field}» є обов’язковим.");
        return text;
    }

    public static decimal Positive(decimal value, string field)
    {
        if (value <= 0)
            throw new DomainException($"Значення поля «{field}» має бути більшим за нуль.");
        return value;
    }

    public static decimal NonNegative(decimal value, string field)
    {
        if (value < 0)
            throw new DomainException($"Значення поля «{field}» не може бути від’ємним.");
        return value;
    }

    public static decimal InRange(decimal value, decimal min, decimal max, string field)
    {
        if (value < min || value > max)
            throw new DomainException($"Значення поля «{field}» має бути в межах {min:0.##}–{max:0.##}.");
        return value;
    }

    public static int InRange(int value, int min, int max, string field) =>
        (int)InRange((decimal)value, min, max, field);
}
