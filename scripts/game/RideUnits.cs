using System;

// Ren and the board stand about 40 world pixels tall. Only convert for display;
// physics, objective checks and saved records use the original world coordinates.
internal static class RideUnits
{
    private const float PixelsPerMeter = 20;
    internal static float Meters(float pixels) => pixels / PixelsPerMeter;
    internal static string Distance(float pixels) => $"{Meters(pixels):0.##} m";
    internal static string Speed(float pixelsPerSecond) => $"{Meters(pixelsPerSecond):0.##} m/s";

    // Never round an unfinished grind up to the target on the live counter.
    internal static string GrindProgress(float pixels, int target) =>
        $"{MathF.Floor(Meters(pixels)*10)/10:0.#}/{Distance(target)}";
}
