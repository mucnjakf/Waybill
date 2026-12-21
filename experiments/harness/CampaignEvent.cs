namespace Waybill.Harness;

/// <summary>What happened to an attempt at a trial, as the campaign's log records it.</summary>
public enum CampaignEvent
{
    Started,
    Kept,
    Excluded,
    Refused,
}
