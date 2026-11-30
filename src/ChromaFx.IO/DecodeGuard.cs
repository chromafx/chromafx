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

using ChromaFx.Core.Exceptions;

namespace ChromaFx.IO;

/// <summary>
/// Maps unexpected decoder failures to <see cref="ImageException"/>.
/// </summary>
internal static class DecodeGuard
{
    internal static T Run<T>(string formatName, Func<T> decode)
    {
        try
        {
            return decode();
        }
        catch (ImageException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ImageException($"{formatName} decode failed: {ex.Message}", ex);
        }
    }

    internal static void Run(string formatName, Action decode)
    {
        Run(
            formatName,
            () =>
            {
                decode();
                return 0;
            }
        );
    }
}
