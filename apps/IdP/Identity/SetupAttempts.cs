// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// Limits the wrong setup codes, for each address and in total: behind a proxy the address is a header, which an attacker
/// can change. The counts are per instance and start again every 15 minutes.
/// </summary>
public sealed class SetupAttempts(TimeProvider time)
{
    public const int PerAddress = 10;
    public const int Total = 100;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, int> _byAddress = new(StringComparer.Ordinal);
    private DateTimeOffset _start;
    private int _total;

    /// <summary>Counts an attempt, before its code is checked; false when there have been too many.</summary>
    public bool TryBegin(string address)
    {
        lock (_lock)
        {
            var now = time.GetUtcNow();
            if (now - _start >= Window)
            {
                _start = now;
                _total = 0;
                _byAddress.Clear();
            }

            var count = _byAddress.GetValueOrDefault(address);
            if (count >= PerAddress || _total >= Total)
            {
                return false;
            }

            _byAddress[address] = count + 1;
            _total++;
            return true;
        }
    }

    /// <summary>The code was right, so the attempt does not count: the form can still fail for other reasons.</summary>
    public void Forgive(string address)
    {
        lock (_lock)
        {
            if (_byAddress.GetValueOrDefault(address) is var count and > 0)
            {
                _byAddress[address] = count - 1;
                _total--;
            }
        }
    }
}
