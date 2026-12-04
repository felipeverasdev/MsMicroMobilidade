using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Domain.ValueObjects;

public sealed record Cpf
{
    public const int Length = 11;

    public string Value { get; }

    private Cpf(string value)
    {
        Value = value;
    }

    public static Cpf Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new UserException("O CPF é obrigatório.", "cpf");

        Span<char> buffer = stackalloc char[Length];
        var digitCount = 0;

        foreach (var c in value)
        {
            if (char.IsAsciiDigit(c))
            {
                if (digitCount == Length)
                    throw new UserException("O CPF deve conter exatamente 11 dígitos numéricos.", "cpf");

                buffer[digitCount++] = c;
                continue;
            }

            if (c is '.' or '-' || char.IsWhiteSpace(c))
                continue;

            throw new UserException("O CPF deve conter apenas dígitos numéricos e pontuação padrão (., -).", "cpf");
        }

        if (digitCount != Length)
            throw new UserException("O CPF deve conter exatamente 11 dígitos numéricos.", "cpf");

        var digits = new string(buffer);

        if (AllDigitsAreEqual(digits))
            throw new UserException("O CPF informado é inválido.", "cpf");

        return new Cpf(digits);
    }

    public string Formatted => $"{Value[..3]}.{Value[3..6]}.{Value[6..9]}-{Value[9..]}";

    public string Masked => $"***.{Value[3..6]}.{Value[6..9]}-**";

    public override string ToString() => Formatted;

    private static bool AllDigitsAreEqual(string digits)
    {
        var first = digits[0];
        for (var i = 1; i < digits.Length; i++)
        {
            if (digits[i] != first)
                return false;
        }

        return true;
    }
}
