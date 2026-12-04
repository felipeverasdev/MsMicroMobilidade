using System.Text.RegularExpressions;

namespace MicroMob.Core.Domain.ValueObjects;

public sealed record Address
{
    private static readonly HashSet<string> ValidStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO",
        "MA", "MT", "MS", "MG", "PA", "PB", "PR", "PE", "PI",
        "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO"
    };

    public string Street { get; }
    public string Number { get; }
    public string? Complement { get; }
    public string Neighborhood { get; }
    public string City { get; }
    public string State { get; }
    public string ZipCode { get; }

    private Address(string street, string number, string? complement, string neighborhood, string city, string state, string zipCode)
    {
        Street = street;
        Number = number;
        Complement = complement;
        Neighborhood = neighborhood;
        City = city;
        State = state;
        ZipCode = zipCode;
    }

    public static Address Create(
        string street,
        string number,
        string neighborhood,
        string city,
        string state,
        string zipCode,
        string? complement = null)
    {
        if (string.IsNullOrWhiteSpace(street))
            throw new ArgumentException("O logradouro é obrigatório.", nameof(street));

        if (string.IsNullOrWhiteSpace(number))
            throw new ArgumentException("O número é obrigatório (use 'S/N' se não houver).", nameof(number));

        if (string.IsNullOrWhiteSpace(neighborhood))
            throw new ArgumentException("O bairro é obrigatório.", nameof(neighborhood));

        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("A cidade é obrigatória.", nameof(city));

        var normalizedState = state?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!ValidStates.Contains(normalizedState))
            throw new ArgumentException($"UF inválida: '{state}'.", nameof(state));

        var cleanZipCode = Regex.Replace(zipCode ?? string.Empty, @"\D", "");
        if (cleanZipCode.Length != 8)
            throw new ArgumentException("O CEP deve conter exatamente 8 dígitos numéricos.", nameof(zipCode));

        return new Address(
            street.Trim(),
            number.Trim(),
            string.IsNullOrWhiteSpace(complement) ? null : complement.Trim(),
            neighborhood.Trim(),
            city.Trim(),
            normalizedState,
            cleanZipCode);
    }

    public string FormattedZipCode => $"{ZipCode[..5]}-{ZipCode[5..]}";

    public string MaskedStreet => MaskPrefix(Street, visibleChars: 3);
    public string MaskedNumber => "***";
    public string? MaskedComplement => string.IsNullOrWhiteSpace(Complement) ? null : "***";
    public string MaskedNeighborhood => MaskPrefix(Neighborhood, visibleChars: 3);
    public string MaskedZipCode => $"{ZipCode[..5]}-***";

    public string Masked
    {
        get
        {
            var complementPart = string.IsNullOrWhiteSpace(MaskedComplement) ? string.Empty : $" - {MaskedComplement}";
            return $"{MaskedStreet}, {MaskedNumber}{complementPart}, {MaskedNeighborhood}, {City} - {State} - {MaskedZipCode}";
        }
    }

    public override string ToString()
    {
        var complementPart = string.IsNullOrWhiteSpace(Complement) ? string.Empty : $" - {Complement}";
        return $"{Street}, {Number}{complementPart}, {Neighborhood}, {City} - {State} - {FormattedZipCode}";
    }

    private static string MaskPrefix(string value, int visibleChars)
    {
        if (value.Length <= visibleChars)
            return "***";

        return $"{value[..visibleChars]}***";
    }
}
