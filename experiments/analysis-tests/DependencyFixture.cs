// Types with dependencies known in advance. Several types and namespaces in one file, because together they are one example.
#pragma warning disable IDE0130 // The namespaces are the modules of the example.
#pragma warning disable CA1812, CA1822 // Never created or called: only read from the compiled assembly.
using Fixture.Pricing;

namespace Fixture.Pricing
{
    internal sealed class Price;

    internal interface IPriced;

    internal class PriceBase;

    [AttributeUsage(AttributeTargets.Class)]
    internal sealed class PricedByAttribute(Type type) : Attribute
    {
        public Type Type { get; } = type;
    }

    internal static class PriceList
    {
        public static int Count => 1;

        public static int Read() => Count;
    }
}

namespace Fixture.Billing
{
    internal sealed class NoDependency
    {
        public int Value { get; set; }
    }

    internal sealed class ByBase : PriceBase;

    internal sealed class ByInterface : IPriced;

    internal sealed class ByGenericArgument
    {
        public List<Price[]> Prices { get; } = [];
    }

    internal sealed class ByConstraint<T>
        where T : PriceBase;

    [PricedBy(typeof(Price))]
    internal sealed class ByAttribute;

    internal sealed class ByCallInLambda
    {
        public Func<int> Read { get; } = () => PriceList.Read();
    }

    internal sealed class ByAsyncBody
    {
        public async Task<int> ReadAsync()
        {
            await Task.Yield();
            return PriceList.Read() + PriceList.Read();
        }
    }
}

namespace Fixture.Common
{
    internal sealed class SharedReader
    {
        public Price? Price { get; set; }
    }
}

namespace Fixture.Billing.Migrations
{
    internal sealed class GeneratedMigration : PriceBase;
}
