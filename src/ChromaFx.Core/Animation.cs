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

using System.Collections;

namespace ChromaFx.Core;

/// <summary>
/// A series of images used in an animation.
/// Frame delays use <b>GIF centiseconds</b> (1 cs = 10 ms), matching GIF / WebP / AVIF / JXL encode paths.
/// </summary>
/// <seealso cref="IList{Image}" />
public partial class Animation : IList<Image>
{
    private readonly List<Image> _frames;
    private readonly List<short> _frameDelays;
    private short _defaultDelayCs;

    /// <summary>
    /// Initializes a new instance of the <see cref="Animation"/> class.
    /// </summary>
    public Animation()
        : this([], 0) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="Animation"/> class with a uniform frame delay.
    /// </summary>
    /// <param name="images">The images.</param>
    /// <param name="delayCs">
    /// Delay applied to every frame (and used for frames added later), in GIF centiseconds (1 = 10 ms).
    /// </param>
    public Animation(IEnumerable<Image> images, short delayCs)
    {
        ArgumentNullException.ThrowIfNull(images);
        _frames = images.ToList();
        _defaultDelayCs = delayCs;
        _frameDelays = new List<short>(_frames.Count);
        for (var i = 0; i < _frames.Count; i++)
            _frameDelays.Add(delayCs);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Animation"/> class with per-frame delays.
    /// </summary>
    /// <param name="images">The images.</param>
    /// <param name="delaysCs">
    /// Per-frame delays in GIF centiseconds; must match <paramref name="images"/> count.
    /// </param>
    public Animation(IEnumerable<Image> images, IEnumerable<short> delaysCs)
    {
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(delaysCs);
        _frames = images.ToList();
        _frameDelays = delaysCs.ToList();
        if (_frameDelays.Count != _frames.Count)
        {
            throw new ArgumentException(
                "Frame delay count must match image count.",
                nameof(delaysCs)
            );
        }

        _defaultDelayCs = _frameDelays.Count > 0 ? _frameDelays[0] : (short)0;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Animation"/> class by copying another animation.
    /// </summary>
    /// <param name="animation">The animation.</param>
    public Animation(Animation animation)
        : this(
            animation ?? throw new ArgumentNullException(nameof(animation)),
            animation._frameDelays
        )
    {
        RepeatCount = animation.RepeatCount;
    }

    /// <inheritdoc />
    public int Count => _frames.Count;

    /// <summary>
    /// Gets or sets a uniform delay applied to all frames, in GIF centiseconds (1 = 10 ms).
    /// Getting returns the first frame's delay (or the default when empty).
    /// Setting applies the value to every frame and the default for future adds.
    /// </summary>
    public short DelayCs
    {
        get => _frameDelays.Count > 0 ? _frameDelays[0] : _defaultDelayCs;
        set => SetAllFrameDelaysCs(value);
    }

    /// <summary>
    /// Gets per-frame delays in GIF centiseconds (same order and length as frames).
    /// </summary>
    public IReadOnlyList<short> FrameDelaysCs => _frameDelays;

    /// <inheritdoc />
    public bool IsReadOnly => false;

    /// <summary>
    /// Gets or sets how many times the animation plays.
    /// 0 means loop indefinitely; 1 means play once; N means play N times.
    /// </summary>
    public ushort RepeatCount { get; set; }

    /// <inheritdoc />
    public Image this[int index]
    {
        get => _frames[index];
        set => _frames[index] = value;
    }

    /// <summary>
    /// Gets the delay for the frame at <paramref name="index"/>, in GIF centiseconds (1 = 10 ms).
    /// </summary>
    public short GetFrameDelayCs(int index) => _frameDelays[index];

    /// <summary>
    /// Sets the delay for the frame at <paramref name="index"/>, in GIF centiseconds (1 = 10 ms).
    /// </summary>
    public void SetFrameDelayCs(int index, short delayCs) => _frameDelays[index] = delayCs;

    /// <summary>
    /// Sets every frame's delay (and the default for frames added later), in GIF centiseconds.
    /// </summary>
    public void SetAllFrameDelaysCs(short delayCs)
    {
        _defaultDelayCs = delayCs;
        for (var i = 0; i < _frameDelays.Count; i++)
            _frameDelays[i] = delayCs;
    }

    /// <summary>
    /// Gets the delay for the frame at <paramref name="index"/> as a <see cref="TimeSpan"/>
    /// (GIF centiseconds × 10 ms).
    /// </summary>
    public TimeSpan GetFrameDelay(int index) => DelayCsToTimeSpan(GetFrameDelayCs(index));

    /// <summary>
    /// Sets the delay for the frame at <paramref name="index"/> from a <see cref="TimeSpan"/>
    /// (rounded to GIF centiseconds).
    /// </summary>
    public void SetFrameDelay(int index, TimeSpan delay) =>
        SetFrameDelayCs(index, TimeSpanToDelayCs(delay));

    /// <summary>
    /// Converts GIF centiseconds to a <see cref="TimeSpan"/> (1 cs = 10 ms).
    /// </summary>
    public static TimeSpan DelayCsToTimeSpan(short delayCs) =>
        TimeSpan.FromMilliseconds(delayCs * 10.0);

    /// <summary>
    /// Converts a duration to GIF centiseconds (rounded, clamped to <see cref="short"/> range).
    /// </summary>
    public static short TimeSpanToDelayCs(TimeSpan delay)
    {
        var cs = (long)Math.Round(delay.TotalMilliseconds / 10.0);
        if (cs > short.MaxValue)
            return short.MaxValue;
        if (cs < short.MinValue)
            return short.MinValue;
        return (short)cs;
    }

    /// <inheritdoc />
    public void Add(Image item)
    {
        _frames.Add(item);
        _frameDelays.Add(_defaultDelayCs);
    }

    /// <inheritdoc />
    public void Clear()
    {
        _frames.Clear();
        _frameDelays.Clear();
    }

    /// <inheritdoc />
    public bool Contains(Image item) => _frames.Contains(item);

    /// <inheritdoc />
    public void CopyTo(Image[] array, int arrayIndex) => _frames.CopyTo(array, arrayIndex);

    /// <inheritdoc />
    public IEnumerator<Image> GetEnumerator() => _frames.GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => _frames.GetEnumerator();

    /// <inheritdoc />
    public int IndexOf(Image item) => _frames.IndexOf(item);

    /// <inheritdoc />
    public void Insert(int index, Image item)
    {
        _frames.Insert(index, item);
        _frameDelays.Insert(index, _defaultDelayCs);
    }

    /// <inheritdoc />
    public bool Remove(Image item)
    {
        var index = _frames.IndexOf(item);
        if (index < 0)
            return false;
        RemoveAt(index);
        return true;
    }

    /// <inheritdoc />
    public void RemoveAt(int index)
    {
        _frames.RemoveAt(index);
        _frameDelays.RemoveAt(index);
    }
}
