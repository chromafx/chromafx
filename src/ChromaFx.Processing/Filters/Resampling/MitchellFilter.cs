/*
 * Copyright 2017–2020 JaCraig
 * Modifications Copyright 2023–2026 Ho Tzin Mein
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

namespace ChromaFx.Processing.Filters.Resampling;

/// <summary>
/// Mitchell filter
/// </summary>
/// <seealso cref="IResamplingFilter"/>
internal class MitchellFilter : ResamplingFilterBase
{
    private const double OneThird = 1d / 3d;

    /// <inheritdoc />
    public override float FilterRadius => 2f;

    /// <inheritdoc />
    public override double GetValue(double value) =>
        KeysCubic.Evaluate(value, OneThird, OneThird);
}
