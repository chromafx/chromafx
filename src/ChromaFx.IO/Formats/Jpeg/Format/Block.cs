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

namespace ChromaFx.IO.Formats.Jpeg.Format;

/// <summary>
/// 8×8 coefficient block. May own its storage or view a slice of a shared slab.
/// </summary>
internal class Block
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Block"/> class with owned storage.
    /// </summary>
    public Block()
    {
        Data = new int[BlockSize];
        Offset = 0;
    }

    /// <summary>
    /// Initializes a view over <paramref name="data"/> starting at <paramref name="offset"/>.
    /// </summary>
    public Block(int[] data, int offset)
    {
        Data = data;
        Offset = offset;
    }

    /// <summary>
    /// Gets the underlying coefficient storage (may be a shared progressive slab).
    /// </summary>
    public int[] Data { get; }

    /// <summary>
    /// Gets the index of this block's first coefficient in <see cref="Data"/>.
    /// </summary>
    public int Offset { get; }

    /// <summary>
    /// Gets or sets the coefficient at the specified zig-zag / natural index within the block.
    /// </summary>
    public int this[int index]
    {
        get => Data[Offset + index];
        set => Data[Offset + index] = value;
    }

    /// <summary>
    /// Clears this block's 64 coefficients.
    /// </summary>
    public void Clear() => Array.Clear(Data, Offset, BlockSize);

    /// <summary>
    /// The block size
    /// </summary>
    public const int BlockSize = 64;
}
