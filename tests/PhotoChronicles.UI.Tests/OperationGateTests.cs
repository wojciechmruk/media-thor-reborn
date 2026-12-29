using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI.Tests;

public sealed class OperationGateTests
{
    [Fact]
    public void TryEnter_WhileBusy_IsRefused()
    {
        var gate = new OperationGate();
        using var pass = gate.TryEnter();

        Assert.NotNull(pass);
        Assert.Null(gate.TryEnter());
    }

    [Fact]
    public void Changed_IsRaisedAtStartAndAfterTheEnd()
    {
        var gate = new OperationGate();
        var seen = new List<bool>();
        gate.Changed += () => seen.Add(gate.IsBusy);

        gate.TryEnter()!.Dispose();

        Assert.Equal([true, false], seen);
    }

    [Fact]
    public void Dispose_Twice_DoesNotReleaseTheNextOperation()
    {
        var gate = new OperationGate();
        var first = gate.TryEnter()!;
        first.Dispose();
        using var second = gate.TryEnter();

        first.Dispose();

        Assert.True(gate.IsBusy);
    }
}
