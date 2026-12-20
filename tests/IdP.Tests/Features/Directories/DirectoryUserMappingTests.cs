// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class DirectoryUserMappingTests
{
    [Fact]
    public void The_identifier_of_Active_Directory_is_a_guid_in_bytes()
    {
        var guid = Guid.NewGuid();
        var directory = new DirectoryDocument { IdAttribute = "objectGUID" };
        var entry = new LdapEntry("cn=x", [new LdapAttribute("objectGUID", [guid.ToByteArray()])]);

        var id = DirectoryConnector.IdOf(directory, entry);

        Assert.Equal(guid.ToString(), id);
        Assert.Equal(guid.ToByteArray(), Assert.IsType<LdapEqualFilter>(DirectoryConnector.IdFilter("objectGUID", id!)).Value.ToArray());
    }

    [Fact]
    public void Only_changes_what_the_directory_manages()
    {
        var directory = new DirectoryDocument
        {
            PhoneNumberAttribute = null,
            TrustEmail = false,
            Attributes = { ["job"] = "title" },
            Groups = [new("cn=a", "mapped"), new("cn=b", "lost")]
        };
        var user = new IdPUser { UserName = "x", PhoneNumber = "1", FirstName = "Old", Attributes = { ["job"] = "old", ["mine"] = "1" }, Groups = ["given", "lost"] };
        var entry = new LdapEntry("cn=x", [new("uid", "x"), new("mail", "x@example.org")]);

        Assert.True(DirectoryUserMapping.Apply(directory, entry, ["mapped"], user));
        Assert.False(DirectoryUserMapping.Apply(directory, entry, ["mapped"], user));

        Assert.Equal(("1", null, "x@example.org", false), (user.PhoneNumber, user.FirstName, user.Email, user.EmailConfirmed));
        Assert.Equal(["mine"], user.Attributes.Keys);
        Assert.Equal(["given", "mapped"], user.Groups);
    }
}
