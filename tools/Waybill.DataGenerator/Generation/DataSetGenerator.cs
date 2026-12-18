using Waybill.DataGenerator.Rows;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Infrastructure.Persistence.Seeding;
using Waybill.Pricing.Domain;
using Waybill.SharedKernel;

namespace Waybill.DataGenerator.Generation;

/// <summary>
/// Generates the preregistered data set (§5.1) in memory. It depends on nothing but its options: no
/// clock, no database and no other source of randomness.
/// </summary>
public static class DataSetGenerator
{
    public static DataSet Generate(DataSetOptions options, PickupSlotOptions pickupSlots)
    {
        var random = new DataSetRandom(options.Seed);
        var calendar = PickupCalendar.Open(random, pickupSlots, options.HistoryDays);
        var planner = new LifecyclePlanner(
            random,
            pickupSlots.FirstDate,
            pickupSlots.Days,
            options.HistoryDays
        );
        var parties = new PartyGenerator(random);
        var tariffs = TariffCatalog.Default();
        var trackingNumbers = new HashSet<string>();
        var builder = new DataSetBuilder(random);

        foreach (var stage in StageMix.Plan(options.Shipments, random))
        {
            var sender = parties.Sender();
            var recipient = parties.Recipient();
            var parcels = ParcelGenerator.Parcels(random);
            var serviceLevel = ParcelGenerator.PickServiceLevel(random);
            var area = DeliveryArea.For(PostalCode.From(sender.Address.PostalCode));
            var slot = calendar.Pick(random, area, planner.PickupDate(stage));
            var sequence = calendar.Reserve(slot);
            if (stage == Stage.Cancelled)
            {
                calendar.Release(slot);
            }

            var booking = new Booking(
                NewTrackingNumber(random, trackingNumbers),
                sender,
                recipient,
                parcels,
                serviceLevel,
                Price(tariffs, serviceLevel, sender, recipient, parcels),
                calendar[slot],
                CourierId.For(area, sequence)
            );
            builder.Add(booking, planner.Plan(stage, calendar[slot], serviceLevel, recipient));
        }

        return builder.Build(calendar.Slots());
    }

    private static string NewTrackingNumber(DataSetRandom random, HashSet<string> issued)
    {
        string trackingNumber;
        do
        {
            trackingNumber = TrackingNumber.Prefix + random.Digits(TrackingNumber.DigitCount);
        } while (!issued.Add(trackingNumber));

        return trackingNumber;
    }

    /// <summary>The price the booking would have been quoted, from the domain's own calculation.</summary>
    private static Money Price(
        IReadOnlyCollection<Tariff> tariffs,
        ServiceLevel serviceLevel,
        PartyRow sender,
        PartyRow recipient,
        IReadOnlyList<ParcelRow> parcels
    ) =>
        PriceCalculator.Calculate(
            tariffs,
            serviceLevel,
            TariffZones.Between(Endpoint(sender), Endpoint(recipient)),
            [.. parcels.Select(Spec)]
        ) switch
        {
            Quote quote => quote.Total,
            RuleViolation violation => throw new InvalidOperationException(violation.Reason),
        };

    private static ParcelSpec Spec(ParcelRow parcel) =>
        ParcelSpec.Create(parcel.WeightKg, parcel.LengthCm, parcel.WidthCm, parcel.HeightCm) switch
        {
            ParcelSpec spec => spec,
            RuleViolation violation => throw new InvalidOperationException(violation.Reason),
        };

    private static RouteEndpoint Endpoint(PartyRow party) =>
        new(PostalCode.From(party.Address.PostalCode), CountryCode.From(party.Address.Country));
}
