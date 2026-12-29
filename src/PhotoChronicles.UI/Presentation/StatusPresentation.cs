using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.Presentation;

public sealed record StatusLook(string LabelKey, string CssClass);

public static class StatusPresentation
{
    private static readonly IReadOnlyDictionary<PlanStatus, StatusLook> Looks =
        new Dictionary<PlanStatus, StatusLook>
        {
            [PlanStatus.Ok] = new("PlanStatus_Ok", "badge badge--ok"),
            [PlanStatus.MultipleLocationsInDay] = new("PlanStatus_MultipleLocationsInDay", "badge badge--warn"),
            [PlanStatus.MissingDate] = new("PlanStatus_MissingDate", "badge badge--error"),
            [PlanStatus.Duplicate] = new("PlanStatus_Duplicate", "badge badge--info"),
            [PlanStatus.Conflict] = new("PlanStatus_Conflict", "badge badge--conflict"),
        };

    public static StatusLook For(PlanStatus status) => Looks[status];
}
