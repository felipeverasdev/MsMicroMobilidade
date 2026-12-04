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

        var trimmed = value.Trim();

        if (trimmed.Length != Length || !trimmed.All(char.IsAsciiDigit))
            throw new UserException("O CPF deve conter exatamente 11 dígitos numéricos puros, sem pontuação.", "cpf");

        if (AllDigitsAreEqual(trimmed) || !HasValidCheckDigits(trimmed))
            throw new UserException("O CPF informado é inválido.", "cpf");

        return new Cpf(trimmed);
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

    private static bool HasValidCheckDigits(string digits)
    {
        var firstCheckDigit = CalculateCheckDigit(digits, length: 9, startWeight: 10);
        if (digits[9] - '0' != firstCheckDigit)
            return false;

        var secondCheckDigit = CalculateCheckDigit(digits, length: 10, startWeight: 11);
        return digits[10] - '0' == secondCheckDigit;
    }

    private static int CalculateCheckDigit(string digits, int length, int startWeight)
    {
        var sum = 0;
        for (var i = 0; i < length; i++)
        {
            sum += (digits[i] - '0') * (startWeight - i);
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
