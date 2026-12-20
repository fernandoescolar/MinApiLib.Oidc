// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Directories;

/// <summary>Copies what a directory says about a user.</summary>
public static class DirectoryUserMapping
{
    /// <summary>Applies an entry to a user. What the directory is not configured to manage stays as it is.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="entry">The user there.</param>
    /// <param name="groups">The ids of the groups here it gives to the user.</param>
    /// <param name="user">The user here.</param>
    /// <returns>Whether something changed.</returns>
    public static bool Apply(DirectoryDocument directory, LdapEntry entry, IReadOnlyCollection<string> groups, IdPUser user)
    {
        var changed = false;

        void Set<T>(T current, T value, Action<T> set)
        {
            if (!EqualityComparer<T>.Default.Equals(current, value))
            {
                set(value);
                changed = true;
            }
        }

        string? Text(string attribute) => entry.Text(attribute)?.Trim() is { Length: > 0 } text ? text : null;

        Set(user.UserName, Text(directory.UserNameAttribute) ?? user.UserName, v => user.UserName = v);
        if (directory.EmailAttribute != null)
        {
            var email = Text(directory.EmailAttribute);
            if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                user.Email = email;
                user.EmailConfirmed = false;
                changed = true;
            }

            Set(user.EmailConfirmed, (user.EmailConfirmed || directory.TrustEmail) && user.Email != null, v => user.EmailConfirmed = v);
        }

        if (directory.FirstNameAttribute != null)
        {
            Set(user.FirstName, Text(directory.FirstNameAttribute), v => user.FirstName = v);
        }

        if (directory.LastNameAttribute != null)
        {
            Set(user.LastName, Text(directory.LastNameAttribute), v => user.LastName = v);
        }

        if (directory.PhoneNumberAttribute != null)
        {
            Set(user.PhoneNumber, Text(directory.PhoneNumberAttribute), v => user.PhoneNumber = v);
        }

        foreach (var (name, attribute) in directory.Attributes)
        {
            if (Text(attribute) is { } value)
            {
                Set(user.Attributes.GetValueOrDefault(name), value, v => user.Attributes[name] = v!);
            }
            else
            {
                changed |= user.Attributes.Remove(name);
            }
        }

        // Only the groups of the mapping come and go; the others were given here.
        var managed = directory.Groups.Select(g => g.GroupId).ToHashSet(StringComparer.Ordinal);
        var wanted = user.Groups.Where(g => !managed.Contains(g) || groups.Contains(g)).Union(groups).ToList();
        if (!wanted.SequenceEqual(user.Groups))
        {
            user.Groups = wanted;
            changed = true;
        }

        if (user.DisabledByDirectory)
        {
            user.DisabledByDirectory = false;
            user.Enabled = true;
            changed = true;
        }

        return changed;
    }
}
