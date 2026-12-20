// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

public class LdapFilterEvaluatorTests
{
    private static readonly LdapEntry Entry = new("uid=alice,ou=users,dc=x",
    [
        new("objectClass", "top", "person"), new("cn", "Alice  Liddell"), new("mail", "alice@example.com", "al@example.com"), new("age", "9"),
        new("createTimestamp", "20260101000000Z"), new("memberOf", "cn=Admins,ou=groups,dc=x")
    ]);

    [Theory]
    [InlineData("(cn=alice liddell)", true)]
    [InlineData("(CN= ALICE LIDDELL )", true)]
    [InlineData("(cn=alice)", false)]
    [InlineData("(cn=al*li*ell)", true)]
    [InlineData("(cn=*liddell)", true)]
    [InlineData("(cn=*e l*)", true)]
    [InlineData("(cn=al*al*)", false)]
    [InlineData("(cn=alice lid*dell)", true)]
    [InlineData("(cn=alice liddell*liddell)", false)]
    [InlineData("(mail=al@example.com)", true)]
    [InlineData("(phone=*)", false)]
    [InlineData("(!(phone=1))", true)]
    [InlineData("(age>=10)", false)]
    [InlineData("(age<=10)", true)]
    [InlineData("(createTimestamp>=20251231000000Z)", true)]
    [InlineData("(memberOf=CN=admins, OU=Groups,DC=X)", true)]
    [InlineData("(memberOf=admins)", false)]
    [InlineData("(memberOf:1.2.840.113556.1.4.1941:=cn=admins,ou=groups,dc=x)", true)]
    [InlineData("(ou=users)", false)]
    [InlineData("(ou:dn:=users)", true)]
    [InlineData("(age:1.2.840.113556.1.4.803:=1)", false)]
    [InlineData("(!(age:1.2.840.113556.1.4.803:=1))", false)]
    [InlineData("(&)", true)]
    [InlineData("(|)", false)]
    [InlineData("(&(objectClass=person)(|(uid=x)(mail=alice*))(!(age=1)))", true)]
    public void Matches_as_a_directory_does(string filter, bool expected) => Assert.Equal(expected, LdapFilterEvaluator.Matches(LdapFilter.Parse(filter), Entry));

    [Theory]
    [InlineData("(objectClass=groupOfNames)", false)]
    [InlineData("(&(objectClass=groupOfNames)(cn=x))", false)]
    [InlineData("(!(objectClass=person))", false)]
    [InlineData("(|(objectClass=groupOfNames)(cn=x))", true)]
    [InlineData("(!(cn=x))", true)]
    public void Knows_which_classes_could_match(string filter, bool expected) => Assert.Equal(expected, LdapFilterEvaluator.CouldMatch(LdapFilter.Parse(filter), ["top", "person"]));

    [Theory]
    [InlineData("(uid=a)", "a")]
    [InlineData("(&(objectClass=person)(UID=a))", "a")]
    [InlineData("(&(|(uid=a)(mail=b))(objectClass=person))", "a b")]
    [InlineData("(&(|(uid=a)(uid=b))(uid=c))", "c")]
    [InlineData("(|(uid=a)(cn=b))", null)]
    [InlineData("(!(uid=a))", null)]
    [InlineData("(uid=a*)", null)]
    public void Finds_the_values_that_narrow_a_search(string filter, string? expected)
    {
        var query = new LdapContainerQuery("ou=users,dc=x", "uid", LdapFilter.Parse(filter), []);

        var found = query.Alternatives("uid", "mail");

        Assert.Equal(expected, found == null ? null : string.Join(' ', found.Select(f => Encoding.UTF8.GetString(f.Value.Span))));
    }
}
