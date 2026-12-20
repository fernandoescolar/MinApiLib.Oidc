// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Tests;

public class DistinguishedNameTests
{
    [Theory]
    [InlineData("uid=alice,ou=users,dc=example,dc=com", "UID = Alice , OU=Users;DC=Example, dc=COM")]
    [InlineData("cn=Doe\\, John,dc=x", "CN=doe\\2C john,DC=X")]
    [InlineData("cn=a+ou=b,dc=x", "ou=B+cn=A,dc=x")]
    [InlineData("cn=Álvaro,dc=x", "cn=\\C3\\81lvaro,dc=x")]
    [InlineData("", " ")]
    public void Names_written_in_another_way_are_equal(string one, string other)
    {
        Assert.Equal(DistinguishedName.Parse(one), DistinguishedName.Parse(other));
        Assert.Equal(DistinguishedName.Parse(one).GetHashCode(), DistinguishedName.Parse(other).GetHashCode());
    }

    [Theory]
    [InlineData("a,b+c=\"d\"<e>;f\\g")]
    [InlineData(" #spaces ")]
    [InlineData("#hash")]
    [InlineData("Ñandú 🦤")]
    public void Any_value_can_be_part_of_a_name(string value)
    {
        var name = DistinguishedName.Parse($"cn={DistinguishedName.Escape(value)},dc=x");

        Assert.Equal(2, name.Names.Count);
        Assert.Equal(value, name.Names[0].Value);
        Assert.Equal(name, DistinguishedName.Parse(name.ToString()));
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("uid=alice,")]
    [InlineData(",dc=x")]
    [InlineData("=x")]
    [InlineData("u id=x")]
    [InlineData("cn=x\\")]
    [InlineData(null)]
    public void Rejects_what_is_not_a_name(string? text) => Assert.False(DistinguishedName.TryParse(text, out _));

    [Fact]
    public void Knows_what_is_under_what()
    {
        var root = DistinguishedName.Parse("dc=example,dc=com");
        var users = DistinguishedName.Parse("ou=users,dc=example,dc=com");
        var alice = DistinguishedName.Parse("uid=alice,ou=Users,DC=example,dc=com");

        Assert.True(alice.IsWithin(root));
        Assert.True(alice.IsWithin(alice));
        Assert.True(alice.IsChildOf(users));
        Assert.False(alice.IsChildOf(root));
        Assert.False(users.IsWithin(alice));
        Assert.False(DistinguishedName.Parse("uid=alice,ou=users,dc=other,dc=com").IsWithin(root));
    }
}
