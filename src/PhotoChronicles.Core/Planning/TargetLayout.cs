namespace PhotoChronicles.Core.Planning;

/// <summary>How files are arranged inside a day or event folder.</summary>
public enum TargetLayout
{
    /// <summary>GoPro/GX010231.MP4</summary>
    DeviceSubfolders,

    /// <summary>2026-12-05_110200_GoPro.MP4</summary>
    SingleFolder,
}
