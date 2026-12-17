using System.Buffers.Binary;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Waybill.DataGenerator.Generation;

/// <summary>
/// The only source of randomness in the data set. Every value, identifiers included, is drawn from one
/// seeded sequence, so the same seed and the same generator code give the same data set.
/// </summary>
[SuppressMessage(
    "Security",
    "CA5394:Do not use insecure randomness",
    Justification = "The data set must be reproducible from its seed; nothing here is secret."
)]
public sealed class DataSetRandom(int seed)
{
    private readonly Random _random = new(seed);

    public int Between(int min, int maxInclusive) => _random.Next(min, maxInclusive + 1);

    public bool Chance(int percent) => _random.Next(100) < percent;

    public T Pick<T>(IReadOnlyList<T> items) => items[_random.Next(items.Count)];

    public T Weighted<T>(IReadOnlyList<(T Value, int Weight)> items)
    {
        var roll = _random.Next(items.Sum(item => item.Weight));
        foreach (var (value, weight) in items)
        {
            if (roll < weight)
            {
                return value;
            }

            roll -= weight;
        }

        throw new UnreachableException("The roll is below the total weight.");
    }

    /// <summary>A duration in whole microseconds, PostgreSQL's timestamp precision.</summary>
    public TimeSpan Duration(TimeSpan min, TimeSpan max) =>
        min + TimeSpan.FromMicroseconds(_random.NextInt64((long)(max - min).TotalMicroseconds));

    public TimeSpan Milliseconds(int min, int max) =>
        Duration(TimeSpan.FromMilliseconds(min), TimeSpan.FromMilliseconds(max));

    public string Digits(int count) => string.Create(count, _random, (digits, random) =>
        {
            for (var i = 0; i < digits.Length; i++)
            {
                digits[i] = (char)('0' + random.Next(10));
            }
        });

    public void Shuffle<T>(T[] items) => _random.Shuffle(items);

    /// <summary>
    /// A version 7 UUID, as the system creates them: the time in milliseconds, then random bits. Here
    /// the random bits come from the seed.
    /// </summary>
    public Guid Version7(DateTimeOffset at)
    {
        Span<byte> bytes = stackalloc byte[16];
        _random.NextBytes(bytes);
        Span<byte> timestamp = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(timestamp, at.ToUnixTimeMilliseconds());
        timestamp[2..].CopyTo(bytes);
        bytes[6] = (byte)(0x70 | (bytes[6] & 0x0F));
        bytes[8] = (byte)(0x80 | (bytes[8] & 0x3F));
        return new Guid(bytes, bigEndian: true);
    }
}
