using Waybill.DataGenerator.Rows;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;

namespace Waybill.DataGenerator.Generation;

/// <summary>
/// Places each shipment's steps in time. The history ends at midnight before the first bookable date:
/// delivered shipments were picked up at least a week earlier, shipments in transit in the last three
/// days, and shipments awaiting pickup are booked into the bookable window.
/// </summary>
public sealed class LifecyclePlanner(
    DataSetRandom random,
    DateOnly firstDate,
    int days,
    int historyDays
)
{
    public const int FailedFirstAttemptInTransitPercent = 10;

    public static IReadOnlyList<(int Value, int Weight)> FailedAttemptsBeforeDelivery { get; } =
    [(0, 85), (1, 12), (2, 3)];

    public static IReadOnlyList<string> FailureReasons { get; } =
    ["Nobody at home", "Address not found", "Recipient refused the parcels", "Business closed"];

    private const int ReceivedByRecipientPercent = 90;

    private const string Reception = "Reception";

    private static readonly TimeSpan BookingHoursStart = TimeSpan.FromHours(7);

    private static readonly TimeSpan BookingHoursEnd = TimeSpan.FromHours(20);

    private static readonly TimeSpan DeliveryHoursStart = TimeSpan.FromHours(9);

    private static readonly TimeSpan DeliveryHoursEnd = TimeSpan.FromHours(18);

    /// <summary>The end of the history: midnight UTC before the first bookable date.</summary>
    public DateTimeOffset HistoryEnd { get; } = At(firstDate, TimeSpan.Zero);

    public DateOnly PickupDate(Stage stage) =>
        firstDate.AddDays(
            stage switch
            {
                Stage.AwaitingPickup => random.Between(0, days - 1),
                Stage.InTransit => random.Between(-3, -1),
                Stage.Delivered => random.Between(-historyDays, -DataSetOptions.MinHistoryDays),
                Stage.Cancelled => random.Between(-historyDays, days - 1),
            }
        );

    public Lifecycle Plan(
        Stage stage,
        PickupSlotRow slot,
        ServiceLevel serviceLevel,
        PartyRow recipient
    )
    {
        var bookedOn = (slot.Date < firstDate ? slot.Date : firstDate).AddDays(
            -random.Between(1, 5)
        );
        var bookedAt = At(bookedOn, random.Duration(BookingHoursStart, BookingHoursEnd));
        var windowOpens = At(slot.Date, slot.WindowStart.ToTimeSpan());
        var pickedUpAt = windowOpens + random.Duration(TimeSpan.Zero, PickupSlot.WindowLength);
        return stage switch
        {
            Stage.AwaitingPickup => new Lifecycle(stage, bookedAt, null, null, []),
            Stage.Cancelled => new Lifecycle(
                stage,
                bookedAt,
                bookedAt
                    + random.Duration(
                        TimeSpan.FromMinutes(10),
                        (windowOpens < HistoryEnd ? windowOpens : HistoryEnd) - bookedAt
                    ),
                null,
                []
            ),
            Stage.InTransit => new Lifecycle(
                stage,
                bookedAt,
                null,
                pickedUpAt,
                InTransitAttempts(slot.Date, serviceLevel)
            ),
            Stage.Delivered => new Lifecycle(
                stage,
                bookedAt,
                null,
                pickedUpAt,
                DeliveredAttempts(slot.Date, serviceLevel, recipient)
            ),
        };
    }

    private List<PlannedAttempt> InTransitAttempts(DateOnly pickupDate, ServiceLevel serviceLevel)
    {
        var attemptAt = AttemptAt(pickupDate.AddDays(TransitDays(serviceLevel)));
        return attemptAt < HistoryEnd && random.Chance(FailedFirstAttemptInTransitPercent)
            ? [PlannedAttempt.Failed(attemptAt, random.Pick(FailureReasons))]
            : [];
    }

    private List<PlannedAttempt> DeliveredAttempts(
        DateOnly pickupDate,
        ServiceLevel serviceLevel,
        PartyRow recipient
    )
    {
        var day = pickupDate.AddDays(TransitDays(serviceLevel));
        var failures = random.Weighted(FailedAttemptsBeforeDelivery);
        List<PlannedAttempt> attempts = [];
        for (var failure = 0; failure < failures; failure++, day = day.AddDays(1))
        {
            attempts.Add(PlannedAttempt.Failed(AttemptAt(day), random.Pick(FailureReasons)));
        }

        var receivedBy = random.Chance(ReceivedByRecipientPercent) ? recipient.Name : Reception;
        attempts.Add(PlannedAttempt.Delivered(AttemptAt(day), receivedBy));
        return attempts;
    }

    private int TransitDays(ServiceLevel serviceLevel) =>
        serviceLevel switch
        {
            ServiceLevel.Express => 1,
            ServiceLevel.Standard => random.Between(1, 2),
            ServiceLevel.Economy => random.Between(2, 3),
        };

    private DateTimeOffset AttemptAt(DateOnly day) =>
        At(day, random.Duration(DeliveryHoursStart, DeliveryHoursEnd));

    private static DateTimeOffset At(DateOnly date, TimeSpan timeOfDay) =>
        new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) + timeOfDay;
}
