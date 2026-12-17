using System.Globalization;
using System.Text;
using Waybill.DataGenerator.Rows;

namespace Waybill.DataGenerator.Generation;

/// <summary>Senders and recipients: plausible names, addresses, e-mail addresses and phone numbers.</summary>
public sealed class PartyGenerator(DataSetRandom random)
{
    /// <summary>The share of recipients abroad, in percent.</summary>
    public const int AbroadPercent = 8;

    private const int MaxHouseNumber = 120;

    private int _people;

    public PartyRow Sender() => Party(random.Weighted(Places.Domestic));

    public PartyRow Recipient() =>
        Party(random.Weighted(random.Chance(AbroadPercent) ? Places.Abroad : Places.Domestic));

    private PartyRow Party(Place place)
    {
        var country = Places.Countries[place.Country];
        var firstName = random.Pick(country.FirstNames);
        var lastName = random.Pick(country.LastNames);
        var person = ++_people;
        var street = string.Create(
            CultureInfo.InvariantCulture,
            $"{random.Pick(country.Streets)} {random.Between(1, MaxHouseNumber)}"
        );
        return new PartyRow(
            $"{firstName} {lastName}",
            string.Create(
                CultureInfo.InvariantCulture,
                $"{Ascii(firstName)}.{Ascii(lastName)}.{person}@example.com"
            ),
            random.Pick(country.PhonePrefixes) + random.Digits(country.PhoneDigits),
            new AddressRow(street, place.City, place.PostalCode, place.Country)
        );
    }

    /// <summary>
    /// A name as it may appear in an e-mail address: lower case, without diacritics. The letters are
    /// mapped one by one because the build uses invariant globalization, under which Unicode
    /// normalization leaves them unchanged.
    /// </summary>
    private static string Ascii(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var character in name.ToLowerInvariant())
        {
            builder.Append(
                character switch
                {
                    'č' or 'ć' => "c",
                    'š' => "s",
                    'ž' => "z",
                    'đ' => "d",
                    'á' => "a",
                    'é' => "e",
                    'í' => "i",
                    'ó' => "o",
                    'ú' or 'ü' => "u",
                    'ñ' => "n",
                    _ when char.IsAsciiLetterLower(character) => character.ToString(),
                    _ => throw new InvalidOperationException(
                        $"Add '{character}' to the letters that names are folded from."
                    ),
                }
            );
        }

        return builder.ToString();
    }
}
