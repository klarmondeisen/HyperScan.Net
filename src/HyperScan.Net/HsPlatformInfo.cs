using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace HyperScan.Net;

/// <summary>
/// CPU features that Hyperscan can utilize.
/// </summary>
[Flags]
public enum HsCpuFeatures : ulong
{
    /// <summary>
    /// No special CPU features.
    /// </summary>
    None = 0,

    /// <summary>
    /// Intel AVX2 support.
    /// </summary>
    AVX2 = 1ul << 2,

    /// <summary>
    /// Intel AVX512 support.
    /// </summary>
    AVX512 = 1ul << 3,

    /// <summary>
    /// Intel AVX512VBMI support.
    /// </summary>
    AVX512VBMI = 1ul << 4
}

/// <summary>
/// CPU tuning options.
/// </summary>
public enum HsCpuTune : uint
{
    /// <summary>
    /// Generic CPU tuning.
    /// </summary>
    Generic = 0,

    /// <summary>
    /// Intel Core family.
    /// </summary>
    IntelCore = 1,

    /// <summary>
    /// Intel Core i7 (Sandy Bridge).
    /// </summary>
    IntelCorei7 = 2,

    /// <summary>
    /// Intel Atom.
    /// </summary>
    IntelAtom = 3,

    /// <summary>
    /// AMD family.
    /// </summary>
    Amd = 4
}

/// <summary>
/// Platform information for cross-platform compilation.
/// </summary>
public class HsPlatformInfo
{
    /// <summary>
    /// Gets or sets CPU tuning guidance.
    /// </summary>
    public HsCpuTune Tune { get; set; }

    /// <summary>
    /// Gets or sets CPU feature flags.
    /// </summary>
    public HsCpuFeatures CpuFeatures { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="HsPlatformInfo"/> class.
    /// </summary>
    public HsPlatformInfo()
    {
        Tune = HsCpuTune.Generic;
        CpuFeatures = HsCpuFeatures.None;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="HsPlatformInfo"/> class.
    /// </summary>
    /// <param name="tune">CPU tuning guidance.</param>
    /// <param name="cpuFeatures">CPU feature flags.</param>
    public HsPlatformInfo(HsCpuTune tune, HsCpuFeatures cpuFeatures)
    {
        Tune = tune;
        CpuFeatures = cpuFeatures;
    }

    /// <summary>
    /// Populates platform information for the current host.
    /// </summary>
    /// <returns>Platform information for the current CPU.</returns>
    public static HsPlatformInfo GetCurrentPlatform()
    {
        var platform = new HsPlatformInfo
        {
            Tune = DetectCpuTune(),
            CpuFeatures = DetectCpuFeatures()
        };
        return platform;
    }

    private static HsCpuTune DetectCpuTune()
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64 &&
            RuntimeInformation.ProcessArchitecture != Architecture.X86)
        {
            return HsCpuTune.Generic;
        }

        // Simple heuristic - in real implementation would use CPUID
        if (Avx2.IsSupported)
        {
            return HsCpuTune.IntelCorei7;
        }

        return HsCpuTune.Generic;
    }

    private static HsCpuFeatures DetectCpuFeatures()
    {
        var features = HsCpuFeatures.None;

        if (Avx2.IsSupported)
        {
            features |= HsCpuFeatures.AVX2;
        }

        // AVX512 detection
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            // AVX512F, AVX512BW, AVX512DQ are baseline for our purposes
            // Note: .NET's Avx512F.IsSupported checks these
            if (System.Runtime.Intrinsics.X86.Avx512F.IsSupported)
            {
                features |= HsCpuFeatures.AVX512;
            }

            // AVX512VBMI is a separate extension
            if (System.Runtime.Intrinsics.X86.Avx512Vbmi.IsSupported)
            {
                features |= HsCpuFeatures.AVX512VBMI;
            }
        }

        return features;
    }
}
