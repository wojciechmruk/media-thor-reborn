using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.UI.State;

/// <summary>A row of the file list: a file, or the heading of a day when files are grouped.</summary>
public abstract record PlanRow
{
    private PlanRow()
    {
    }

    public sealed record Heading(PlanGroup Group, bool IsExpanded) : PlanRow;

    public sealed record File(PlanItem Item) : PlanRow;
}
