using System.Collections.Generic;
using System.Collections.Immutable;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace DbModelGenerator.Test;

public sealed class TemplateGeneratorTest
{
    [SetUp]
    public void Setup()
    {
        ColumnParser.SetMappings(new Dictionary<string, ParameterType>
                { { "jsonb", new ParameterType("JsonDocument", "System.Text.Json") } }
            .ToImmutableDictionary());
    }

    [Test]
    public void GenerateAClassForOneTable()
    {
        var table = new Table("user_profile",
            [new Column("id", "string", false, false, false)],
            ["id"]);

        var actual = TemplateGenerator.GenerateClass("Project.Generated.Global", table, [], null, null, "db");

        const string expected = @"
namespace Project.Generated.Global;

public sealed record UserProfileDb(
    string Id
);";
        ClassicAssert.AreEqual(expected, actual);
    }

    [Test]
    public void GenerateUpperCaseIdentifiersAsFoldedByPostgres()
    {
        var table = new Table("ANALYSIS",
            [
                new Column("PROMPT", "int", true, false, false),
                new Column("ocr_ID", "string", false, false, false),
                new Column("firstName", "string", false, false, false)
            ],
            []);

        var actual = TemplateGenerator.GenerateClass("Project.Generated.Global", table, [], null, null, "db");

        const string expected = @"
namespace Project.Generated.Global;

public sealed record AnalysisDb(
    int? Prompt,
    string OcrId,
    string FirstName
);";
        ClassicAssert.AreEqual(expected, actual);
    }

    [Test]
    public void GenerateAClassWithArrayColumns()
    {
        var table = new Table("notification",
            [
                new Column("push_method", "ImmutableList<string>", true, false, false),
                new Column("user_ids", "ImmutableList<Guid>", false, false, false)
            ],
            []);

        var actual = TemplateGenerator.GenerateClass("Project.Generated.Global", table, [], null, null, "Db");

        const string expected = @"using System;
using System.Collections.Immutable;

namespace Project.Generated.Global;

public sealed record NotificationDb(
    ImmutableList<string>? PushMethod,
    ImmutableList<Guid> UserIds
);";
        ClassicAssert.AreEqual(expected, actual);
    }

    [Test]
    public void GenerateAClassForOneTableWithUsing()
    {
        var table = new Table("user_profile",
            [new Column("id", "Guid", false, false, false)],
            ["id"]);

        var actual = TemplateGenerator.GenerateClass("Project.Generated.Global", table, [], null, null, "Db");

        const string expected = @"using System;

namespace Project.Generated.Global;

public sealed record UserProfileDb(
    Guid Id
);";
        ClassicAssert.AreEqual(expected, actual);
    }


    [Test]
    public void GenerateAClassForOneTableWithUsingAndIdentity()
    {
        var table = new Table("user_profile",
            [new Column("id", "Guid", false, false, false)],
            ["id"]);

        var actual =
            TemplateGenerator.GenerateClass("Project.Generated.Global", table, ["Odin.Api.IIdentity"], null, null,
                "Db");

        const string expected = @"using System;
using Odin.Api;

namespace Project.Generated.Global;

public sealed record UserProfileDb(
    Guid Id
) : IIdentity<Guid>;";
        ClassicAssert.AreEqual(expected, actual);
    }

    [Test]
    public void GenerateAClassForOneTableWithUsingAndIdentityWithoutId()
    {
        var table = new Table("user_profile",
            [
                new Column("role_id", "int", false, true, true),
                new Column("group_id", "int", false, false, false)
            ],
            ["role_id", "group_id"]);

        var actual =
            TemplateGenerator.GenerateClass("Project.Generated.Global", table,
                [
                    "Odin.Api.IIdentity",
                    "Odin.Api.IRoleEntity(role_id)",
                    "Odin.Api.IGroupEntity(role_id,group_id!)",
                    "Odin.Api.Entity.IDbEntity(model_id,created_by,creation_date,modified_by,modification_date)"
                ],
                "Odin.Api.PrimaryKey",
                "Odin.Api.Generated",
                null);

        const string expected = @"using Odin.Api;

namespace Project.Generated.Global;

public sealed record UserProfile(
    [PrimaryKey]
    [Generated]
    int? RoleId,
    [PrimaryKey]
    int GroupId
) : IRoleEntity, IGroupEntity<int>;";
        ClassicAssert.AreEqual(expected, actual);
    }

    [Test]
    public void GenerateAClassForOneTableWithMultipleUsings()
    {
        var table = new Table("user_profile",
            [
                new Column("id", "Guid", false, false, false),
                new Column("vector", "Vector", false, false, false),
                new Column("json", "JsonDocument", true, false, false)
            ],
            ["id"]);

        var actual =
            TemplateGenerator.GenerateClass("Project.Generated.Global", table,
                [
                    "Odin.Api.IIdentity",
                    "Odin.Api.IRoleEntity(role_id)",
                    "Odin.Api.IGroupEntity(role_id,group_id!)",
                    "Odin.Api.Entity.IDbEntity(model_id,created_by,creation_date,modified_by,modification_date)"
                ],
                "Odin.Api.PrimaryKey",
                "Odin.Api.Generated",
                null);

        const string expected = @"using System;
using Pgvector;
using System.Text.Json;
using Odin.Api;

namespace Project.Generated.Global;

public sealed record UserProfile(
    [PrimaryKey]
    Guid Id,
    Vector Vector,
    JsonDocument? Json
) : IIdentity<Guid>;";
        ClassicAssert.AreEqual(expected, actual);
    }
}