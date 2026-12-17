using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Domain.Common;

namespace Waybill.Infrastructure.Persistence.Configurations;

internal static class MoneyMapping
{
    public const int Precision = 10;

    public const int Scale = 2;

    public static void Configure(ComplexPropertyBuilder<Money> money) =>
        money.Property(m => m.Amount).HasPrecision(Precision, Scale);
}
