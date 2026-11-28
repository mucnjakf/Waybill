using Waybill.Domain.Common;

namespace Waybill.Domain.Shipments;

/// <summary>The sender or the recipient of a shipment.</summary>
public sealed record Party(string Name, string Email, string Phone, Address Address);
