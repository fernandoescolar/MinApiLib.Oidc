// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Directories;

/// <summary>
/// Limits the wrong passwords of the users that have no account here yet, which is where the other failures are counted.
/// The counts are per instance.
/// </summary>
public sealed class DirectoryAttempts(IOptions<IdPOptions> options, TimeProvider time)
{
    private const int MaxEntries = 10_000;

    private readonly Lock _lock = new();
    private readonly Dictionary<string, (int Count, DateTimeOffset Until)> _failures = new(StringComparer.Ordinal);

    /// <summary>Whether there have been too many for that user.</summary>
    public bool IsLocked(string directory, string id)
    {
        lock (_lock)
        {
            return _failures.TryGetValue(Key(directory, id), out var failure) && failure.Until > time.GetUtcNow() && failure.Count >= options.Value.Password.MaxFailedAttempts;
        }
    }

    public void Fail(string directory, string id)
    {
        lock (_lock)
        {
            var now = time.GetUtcNow();
            if (_failures.Count >= MaxEntries)
            {
                foreach (var old in _failures.Where(f => f.Value.Until <= now).Select(f => f.Key).ToList())
                {
                    _failures.Remove(old);
                }
            }

            var key = Key(directory, id);
            var count = _failures.TryGetValue(key, out var failure) && failure.Until > now ? failure.Count : 0;
            _failures[key] = (count + 1, now.AddMinutes(options.Value.Password.LockoutMinutes));
        }
    }

    // An alias has no slash.
    private static string Key(string directory, string id) => directory + "/" + id;
}
