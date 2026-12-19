# Data generator

Creates the seed state every trial starts from (preregistration §5.1): the databases of the monolith and of every service, migrated the way these migrate them, Pricing's tariff table, all pickup slots, and 100,000 shipments with their payments, delivery jobs, tracking events and notifications. From S1 on, each table is written to the schema of the module that owns it, and Notifications also gets the contact details of every confirmed shipment, the copy it keeps from the confirmation events. The data set itself is the same in every stage.

## Run

Against newly created, empty databases, before the application starts on them:

```sh
SERVER="Host=localhost;Port=5432;Username=postgres;Password=..."
dotnet run --project tools/Waybill.DataGenerator -- --ConnectionStrings:waybill="$SERVER;Database=waybill" --ConnectionStrings:notifications="$SERVER;Database=notifications" --ConnectionStrings:tracking="$SERVER;Database=tracking" --ConnectionStrings:pricing="$SERVER;Database=pricing" --ConnectionStrings:billing="$SERVER;Database=billing" --ConnectionStrings:delivery="$SERVER;Database=delivery"
```

It creates the databases that do not exist, applies the migrations, loads each database in one transaction with PostgreSQL's binary `COPY`, and finishes with `VACUUM (ANALYZE)`. On the laptop this takes about 20 s. It refuses a database that already holds data: once the Delivery service has started on its database, the pickup slots have random identifiers.

The settings are in `appsettings.json`: the seed, the number of shipments, the days of history, and the pickup slot window. The window must match `Waybill:PickupSlots` of the Delivery service, so that the service's own seeding finds every slot already in place.

## Determinism

Every value, identifiers and tracking numbers included, comes from one random sequence seeded with `20261128`. The same seed and the same generator code give the same data set: two runs produce identical tables. Any change to the generator's code changes the data set, so the data set is identified by the seed together with the commit.

## What it generates

The history ends at midnight UTC before the first bookable date (4 January 2027). It holds 56 days of pickups before that date and the 14 bookable days from it.

| Status | Share | Pickup | Timeline |
|---|---|---|---|
| Awaiting pickup | 10 % | in the bookable window | booked |
| In transit | 30 % | in the last 3 days | booked, picked up; up to 10 % with one failed attempt, if it fell before the end of the history |
| Delivered | 55 % | 7 to 56 days back | booked, picked up, 0 to 2 failed attempts (85 / 12 / 3 %), delivered |
| Cancelled | 5 % | either; the slot is released | booked, cancelled |

The preregistration fixes the shares. The rest are the generator's own choices:

- **Senders:** 20 Croatian cities, weighted roughly by size (Zagreb 30 %).
- **Recipients:** 8 % abroad (Germany, Italy, France, Spain), the rest in Croatia.
- **Service level:** Economy 25 %, Standard 55 %, Express 20 %.
- **Transit time before the first delivery attempt:** 1 day for Express, 1–2 for Standard, 2–3 for Economy.
- **Parcels per shipment:** 1 (75 %), 2 (18 %) or 3 (7 %). Weights follow the tariff's weight bands, with most parcels under 3 kg.
- **Prices:** from the domain's own price calculation.
- **Couriers:** each courier is the one the booking's slot sequence would have assigned.
- **Rows:** they match what the system writes: the same statuses, tracking texts, notification recipients and channels, and the steps of a request a few milliseconds apart.
- **Recipient of a delivery:** 90 % the recipient, 10 % "Reception".

The data set has 256,610 tracking events, fewer than the roughly 600,000 that §5.1 expects; `docs/deviations.md` explains why.
