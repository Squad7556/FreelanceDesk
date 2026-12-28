using System.Security.Cryptography;
using FreelanceDesk.Models;

namespace FreelanceDesk.Core;

/// <summary>Дані користувача поточного сеансу.</summary>
public sealed record SessionUser(Guid Id, string Login, string DisplayName);

/// <summary>Обчислення та перевірка похідного значення пароля (PBKDF2 із сіллю).</summary>
public static class PasswordSecurity
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    public static (string Hash, string Salt) Create(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(password, salt);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public static bool Verify(string password, string hashBase64, string saltBase64)
    {
        try
        {
            var expected = Convert.FromBase64String(hashBase64);
            var actual = Derive(password, Convert.FromBase64String(saltBase64));
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
}

/// <summary>Автентифікація менеджера за логіном і паролем.</summary>
public static class AuthService
{
    public const string FailureMessage = "Неправильний логін або пароль.";

    /// <summary>Повертає користувача сеансу або null, не розкриваючи, яке саме поле неправильне.</summary>
    public static SessionUser? Authenticate(IEnumerable<UserAccount> accounts, string login, string password)
    {
        var name = (login ?? "").Trim();
        if (name.Length == 0 || string.IsNullOrEmpty(password)) return null;

        var account = accounts.FirstOrDefault(a =>
            a.IsActive && string.Equals(a.Login, name, StringComparison.OrdinalIgnoreCase));
        if (account is null) return null;

        return PasswordSecurity.Verify(password, account.PasswordHash, account.PasswordSalt)
            ? new SessionUser(account.Id, account.Login, account.DisplayName)
            : null;
    }
}
