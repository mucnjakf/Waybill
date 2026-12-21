namespace Waybill.Harness;

/// <summary>The operations of the mix, named as in the preregistration (§3.2). O6, O7, O8 and O11 are not in the mix.</summary>
public enum Operation
{
    /// <summary>Get tracking timeline.</summary>
    O1,

    /// <summary>Get shipment.</summary>
    O2,

    /// <summary>Book shipment.</summary>
    O3,

    /// <summary>Cancel shipment.</summary>
    O4,

    /// <summary>Get quote.</summary>
    O5,

    /// <summary>Confirm pickup.</summary>
    O9,

    /// <summary>Record delivery attempt.</summary>
    O10,
}
