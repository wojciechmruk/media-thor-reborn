using PhotoChronicles.Core.Execution;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Data;

/// <summary>Two-way mapping between an enum and the text stored in the database.</summary>
internal sealed class EnumText<T>(params (T Value, string Text)[] pairs)
    where T : struct, Enum
{
    private readonly Dictionary<T, string> _texts = pairs.ToDictionary(pair => pair.Value, pair => pair.Text);
    private readonly Dictionary<string, T> _values = pairs.ToDictionary(pair => pair.Text, pair => pair.Value);

    public string ToText(T value) => _texts[value];

    public T ToValue(string text) => _values[text];
}

internal static class EnumText
{
    public static readonly EnumText<CalendarEntryKind> EntryKind = new(
        (CalendarEntryKind.Approved, "approved"),
        (CalendarEntryKind.Proposal, "proposal"));

    public static readonly EnumText<DeviceCategory> Category = new(
        (DeviceCategory.Phone, "phone"),
        (DeviceCategory.Camera, "camera"),
        (DeviceCategory.ActionCamera, "action_camera"),
        (DeviceCategory.Drone, "drone"),
        (DeviceCategory.Messenger, "messenger"));

    public static readonly EnumText<MediaKind> Media = new(
        (MediaKind.Photo, "photo"),
        (MediaKind.Video, "video"));

    public static readonly EnumText<ScannedFileKind> FileKind = new(
        (ScannedFileKind.Photo, "photo"),
        (ScannedFileKind.Video, "video"),
        (ScannedFileKind.Companion, "companion"));

    public static readonly EnumText<FolderRole> Folder = new(
        (FolderRole.Source, "source"),
        (FolderRole.Target, "target"));

    public static readonly EnumText<ExecutionMode> Mode = new(
        (ExecutionMode.Copy, "copy"),
        (ExecutionMode.Move, "move"));

    public static readonly EnumText<FileActionKind> Action = new(
        (FileActionKind.Copy, "copy"),
        (FileActionKind.Move, "move"),
        (FileActionKind.SetAside, "set_aside"));

    public static readonly EnumText<SessionStatus> Session = new(
        (SessionStatus.Running, "running"),
        (SessionStatus.Completed, "completed"),
        (SessionStatus.Cancelled, "cancelled"),
        (SessionStatus.Failed, "failed"),
        (SessionStatus.Undone, "undone"),
        (SessionStatus.PartiallyUndone, "partially_undone"));

    public static readonly EnumText<TargetLayout> Layout = new(
        (TargetLayout.DeviceSubfolders, "device_subfolders"),
        (TargetLayout.SingleFolder, "single_folder"));

    public static readonly EnumText<DateSource> Date = new(
        (DateSource.ExifOriginal, "exif_original"),
        (DateSource.ExifDigitized, "exif_digitized"),
        (DateSource.ExifModified, "exif_modified"),
        (DateSource.VideoCreated, "video_created"),
        (DateSource.FileName, "file_name"),
        (DateSource.FolderName, "folder_name"),
        (DateSource.FileCreated, "fs_created"),
        (DateSource.FileModified, "fs_modified"),
        (DateSource.Manual, "manual"));

    public static readonly EnumText<ScanStatus> Scan = new(
        (ScanStatus.Running, "running"),
        (ScanStatus.Completed, "completed"),
        (ScanStatus.Cancelled, "cancelled"),
        (ScanStatus.Failed, "failed"));

    public static readonly EnumText<PlanStatus> Status = new(
        (PlanStatus.Ok, "ok"),
        (PlanStatus.MultipleLocationsInDay, "multiple_locations"),
        (PlanStatus.MissingDate, "missing_date"),
        (PlanStatus.Duplicate, "duplicate"),
        (PlanStatus.Conflict, "conflict"));
}
