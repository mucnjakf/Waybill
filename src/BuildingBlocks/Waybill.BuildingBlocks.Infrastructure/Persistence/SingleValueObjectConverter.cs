using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>Stores a single-value object as its primitive value and recreates it through <c>From</c>.</summary>
public sealed class SingleValueObjectConverter<TSelf, TValue>()
    : ValueConverter<TSelf, TValue>(valueObject => valueObject.Value, value => Create(value))
    where TSelf : class, ISingleValueObject<TSelf, TValue>
    where TValue : notnull
{
    // Expression trees cannot call a static abstract member directly, so the call goes through here.
    private static TSelf Create(TValue value) => TSelf.From(value);
}
