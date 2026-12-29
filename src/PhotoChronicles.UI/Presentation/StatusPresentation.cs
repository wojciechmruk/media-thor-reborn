using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.Presentation;

public sealed record StatusLook(string Label, string CssClass);

public static class StatusPresentation
{
    private static readonly IReadOnlyDictionary<PlanStatus, StatusLook> Looks =
        new Dictionary<PlanStatus, StatusLook>
        {
            [PlanStatus.Ok] = new("OK", "badge badge--ok"),
            [PlanStatus.MultipleLocationsInDay] = new("2 lokalizacje", "badge badge--warn"),
            [PlanStatus.MissingDate] = new("Brak daty", "badge badge--error"),
            [PlanStatus.Duplicate] = new("Duplikat", "badge badge--info"),
            [PlanStatus.Conflict] = new("Konflikt", "badge badge--conflict"),
        };

    public static StatusLook For(PlanStatus status) => Looks[status];
}
