/*
 * Copyright 2026 Ho Tzin Mein
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace ChromaFx.Processing.Analysis;

/// <summary>
/// Estimated subject location returned by <see cref="ImageAnalysis.EstimateSubject"/>.
/// </summary>
/// <param name="CenterX">Normalized horizontal center (0–1, left to right).</param>
/// <param name="CenterY">Normalized vertical center (0–1, top to bottom).</param>
/// <param name="Confidence">
/// How concentrated the salient region is (0–1). Near 0 for flat or evenly busy images, where the
/// center falls back toward the middle of the frame.
/// </param>
public readonly record struct SubjectEstimate(float CenterX, float CenterY, float Confidence)
{
    /// <summary>Frame center with zero confidence.</summary>
    public static SubjectEstimate Centered => new(0.5f, 0.5f, 0f);
}
