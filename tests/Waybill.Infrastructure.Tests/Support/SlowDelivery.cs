namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Holds up what Delivery does in a transaction until it is let go.</summary>
internal sealed class SlowDelivery
{
    private TaskCompletionSource? _heldUp;

    /// <summary>Completed when Delivery may go on.</summary>
    public Task Ready => _heldUp?.Task ?? Task.CompletedTask;

    public void HoldUp() => _heldUp = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void LetGo() => _heldUp!.SetResult();
}
