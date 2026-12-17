using Waybill.Domain.Common;

namespace Waybill.Domain.Shipments;

/// <summary>The sender or the recipient of a shipment.</summary>
public sealed record Party(string Name, string Email, string Phone, Address Address)
{
    /// <summary>
    /// For the persistence mapping only, which cannot pass the nested address to the constructor and
    /// sets the properties afterwards instead.
    /// </summary>
    private Party()
        : this(null!, null!, null!, null!) { }
}
