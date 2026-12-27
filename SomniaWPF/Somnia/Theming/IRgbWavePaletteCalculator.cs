// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Theming;

// Verilen faz açısına göre hareketli RGB dalga karesini hesaplayan sözleşme.
// Contract that computes an animated RGB wave frame for a given phase angle.
public interface IRgbWavePaletteCalculator
{
    RgbWaveFrame ComputeFrame(double phaseDegrees);
}
