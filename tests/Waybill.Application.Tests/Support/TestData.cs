using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Shipments;

namespace Waybill.Application.Tests.Support;

/// <summary>Valid domain objects for tests, so that each test only spells out what it is about.</summary>
internal static class TestData
{
    public const string SenderPostalCode = "10000";

    public static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly PickupDate = new(2026, 12, 2);

    public static Party Sender { get; } =
        new(
            "Ana Horvat",
            "ana.horvat@example.com",
            "+385911111111",
            new Address(
                "Ilica 1",
                "Zagreb",
                PostalCode.From(SenderPostalCode),
                CountryCode.From("HR")
            )
        );

    public static Party Recipient { get; } =
        new(
            "Ivo Ivić",
            "ivo.ivic@example.com",
            "+385922222222",
            new Address("Riva 2", "Split", PostalCode.From("21000"), CountryCode.From("HR"))
        );

    public static LockerId Locker { get; } = LockerId.From("L02-1");

    public static DeliveryArea SenderArea { get; } =
        DeliveryArea.For(PostalCode.From(SenderPostalCode));

    public static Parcel ParcelOf(decimal weightKg) =>
        Parcel.Create(weightKg, 30, 20, 10).ShouldSucceed();

    public static PickupSlot SlotIn(DeliveryArea area, int capacity = 10) =>
        PickupSlot.Open(area, PickupDate, new TimeOnly(8, 0), capacity, Now);
}
