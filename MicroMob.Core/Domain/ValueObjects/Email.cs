using System.Text.RegularExpressions;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Domain.ValueObjects;

public sealed partial record Email
{
    public const int MaxLength = 150;

    public string Value { get; }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new UserException("O e-mail é obrigatório.", "email");

        var normalized = value.Trim().ToLowerInvariant();

        if (normalized.Length > MaxLength)
            throw new UserException($"O e-mail deve conter no máximo {MaxLength} caracteres.", "email");

        if (!IsValidFormat(normalized))
            throw new UserException("O e-mail informado é inválido.", "email");

        return new Email(normalized);
    }

    public string Masked
    {
        get
        {
            var atIndex = Value.IndexOf('@');
            if (atIndex <= 1)
                return $"***{Value[atIndex..]}";

            return $"{Value[0]}***{Value[atIndex..]}";
        }
    }

    public override string ToString() => Value;

    private static bool IsValidFormat(string normalized)
    {
        if (!EmailRegex().IsMatch(normalized) || normalized.Contains(".."))
            return false;

        var parts = normalized.Split('@');
        if (parts.Length != 2)
            return false;

        var localPart = parts[0];
        var domainPart = parts[1];

        if (localPart.StartsWith('.') || localPart.EndsWith('.'))
            return false;

        if (domainPart.StartsWith('.') || domainPart.EndsWith('.'))
            return false;

        return true;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();
}
