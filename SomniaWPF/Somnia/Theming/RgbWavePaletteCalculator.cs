// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Theming;

// RGB klavye gökkuşağı dalgasını koyu cam arayüzle uyumlu, okunaklı ve akıcı biçimde hesaplar.
// Computes a smooth RGB keyboard rainbow wave tuned for high legibility on dark glass surfaces.
public sealed class RgbWavePaletteCalculator : IRgbWavePaletteCalculator
{
    // Dalga boyunca her gradyan durağı arasındaki faz kayması (derece).
    // Phase offset in degrees between consecutive gradient stops across the wave.
    private const double StopHueStepDegrees = 48.0;

    // Koyu zemin üzerinde canlı ama göz yormayan doygunluk ve parlaklık değerleri.
    // Vivid yet comfortable saturation and brightness values over a deep dark base.
    private const double WaveSaturation = 0.84;
    private const double WaveValue = 0.94;

    public RgbWaveFrame ComputeFrame(double phaseDegrees)
    {
        double normalizedPhase = NormalizeDegrees(phaseDegrees);
        double radians = normalizedPhase * (Math.PI / 180.0);

        // 5 duraklı çapraz RGB dalga spektrumu (klavye dalga akışı gibi soldan sağa kayar).
        // 5-stop diagonal RGB wave spectrum flowing continuously across the surface like an RGB keyboard wave.
        RgbColorValue stop0 = FromHsv(normalizedPhase, WaveSaturation, WaveValue, alpha: 84);
        RgbColorValue stop1 = FromHsv(normalizedPhase + StopHueStepDegrees, WaveSaturation, WaveValue, alpha: 66);
        RgbColorValue stop2 = FromHsv(normalizedPhase + (StopHueStepDegrees * 2), WaveSaturation, WaveValue, alpha: 58);
        RgbColorValue stop3 = FromHsv(normalizedPhase + (StopHueStepDegrees * 3), WaveSaturation, WaveValue, alpha: 66);
        RgbColorValue stop4 = FromHsv(normalizedPhase + (StopHueStepDegrees * 4), WaveSaturation, WaveValue, alpha: 80);

        // İki yumuşak aurora ışık dalgası: ters yönlerde süzülerek derinlik ve dalga hareketi verir.
        // Two soft aurora light waves gliding in counter-phase to create organic wave depth.
        RgbColorValue glowPrimary = FromHsv(normalizedPhase + 24.0, 0.88, 0.98, alpha: 108);
        RgbColorValue glowSecondary = FromHsv(normalizedPhase + 188.0, 0.86, 0.96, alpha: 96);

        // Hero kartı kenarlığı için dalgayla eşzamanlı nefes alan parlak kenar rengi.
        // Wave-synchronized accent border color for the hero card.
        RgbColorValue heroBorder = FromHsv(normalizedPhase + 36.0, 0.82, 0.98, alpha: 112);

        double glowPrimaryX = 0.28 + (0.24 * Math.Cos(radians));
        double glowPrimaryY = 0.24 + (0.16 * Math.Sin(radians * 1.15));
        double glowSecondaryX = 0.72 - (0.24 * Math.Cos(radians * 0.9));
        double glowSecondaryY = 0.74 - (0.18 * Math.Sin(radians));

        return new RgbWaveFrame(
            stop0,
            stop1,
            stop2,
            stop3,
            stop4,
            glowPrimary,
            glowSecondary,
            heroBorder,
            glowPrimaryX,
            glowPrimaryY,
            glowSecondaryX,
            glowSecondaryY);
    }

    // Açıyı [0, 360) aralığına normalize eder.
    // Normalizes an angle in degrees into the [0, 360) range.
    public static double NormalizeDegrees(double degrees)
    {
        double result = degrees % 360.0;
        return result < 0.0 ? result + 360.0 : result;
    }

    // HSV renk uzayından ARGB renk değerine dönüşüm yapar.
    // Converts an HSV color specification into an ARGB RgbColorValue.
    public static RgbColorValue FromHsv(double hueDegrees, double saturation, double value, byte alpha)
    {
        double h = NormalizeDegrees(hueDegrees);
        double s = Math.Clamp(saturation, 0.0, 1.0);
        double v = Math.Clamp(value, 0.0, 1.0);

        double chroma = v * s;
        double sector = h / 60.0;
        double x = chroma * (1.0 - Math.Abs((sector % 2.0) - 1.0));
        double m = v - chroma;

        (double rPrime, double gPrime, double bPrime) = sector switch
        {
            < 1.0 => (chroma, x, 0.0),
            < 2.0 => (x, chroma, 0.0),
            < 3.0 => (0.0, chroma, x),
            < 4.0 => (0.0, x, chroma),
            < 5.0 => (x, 0.0, chroma),
            _ => (chroma, 0.0, x)
        };

        byte r = (byte)Math.Round(Math.Clamp((rPrime + m) * 255.0, 0.0, 255.0));
        byte g = (byte)Math.Round(Math.Clamp((gPrime + m) * 255.0, 0.0, 255.0));
        byte b = (byte)Math.Round(Math.Clamp((bPrime + m) * 255.0, 0.0, 255.0));

        return new RgbColorValue(alpha, r, g, b);
    }
}
