namespace Waybill.DataGenerator.Generation;

/// <summary>What a country's people, streets and phone numbers look like.</summary>
/// <param name="Code">The ISO 3166 country code.</param>
/// <param name="FirstNames">Common first names.</param>
/// <param name="LastNames">Common surnames.</param>
/// <param name="Streets">Street names.</param>
/// <param name="PhonePrefixes">International prefixes of mobile numbers.</param>
/// <param name="PhoneDigits">How many digits follow the prefix.</param>
public sealed record Country(
    string Code,
    IReadOnlyList<string> FirstNames,
    IReadOnlyList<string> LastNames,
    IReadOnlyList<string> Streets,
    IReadOnlyList<string> PhonePrefixes,
    int PhoneDigits
);
