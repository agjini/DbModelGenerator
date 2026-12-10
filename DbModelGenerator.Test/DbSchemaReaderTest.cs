using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using DeepEqual.Syntax;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace DbModelGenerator.Test;

[TestFixture]
public class DbSchemaReaderTest
{
    [SetUp]
    public void Setup()
    {
        ColumnParser.SetMappings(new Dictionary<string, ParameterType>
                {
                    { "jsonb", new ParameterType("JsonDocument", "System.Text.Json") },
                    { "json", new ParameterType("Json", "System.Text.Json") }
                }
            .ToImmutableDictionary());
    }

    private static ImmutableList<InputFile> GetDirectoryContent(string scriptDirectory)
    {
        var scriptNamespace = Path.GetFileName(scriptDirectory);

        if (scriptNamespace == null)
        {
            throw new ArgumentException($"Project script namespace not found for '{scriptDirectory}' !");
        }

        return Directory.GetFiles(scriptDirectory).OrderBy(f => f, StringComparer.Ordinal)
            .Select(file => new InputFile(file, File.ReadAllText(file, Encoding.UTF8))).ToImmutableList();
    }

    [Test]
    public void ShouldGenerateModelFromScripts()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts");
        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var brandTable = new Table("brand", [
            new Column("id", "int", false, false, true),
            new Column("name", "string", false, false, false),
            new Column("logo", "string", true, false, false),
            new Column("archived", "bool", true, false, false),
            new Column("color", "string", false, false, false),
            new Column("external_id", "string", true, false, false)
        ], ["id"]);
        ImmutableList<Table> expected = [brandTable];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts2()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts2");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var brandTable = new Table("brand", [
            new Column("id", "int", false, false, true),
            new Column("name", "string", false, false, false),
            new Column("logo", "string", true, false, false),
            new Column("archived", "bool", true, false, false),
            new Column("color", "string", false, false, false),
            new Column("external_id", "string", true, false, false)
        ], ["id"]);
        var bbbTable = new Table("bbbb", [
            new Column("id", "int", false, false, true),
            new Column("name", "string", false, false, false),
            new Column("logo", "string", true, false, false)
        ], ["id"]);
        ImmutableList<Table> expected = [bbbTable, brandTable];
        actual.Tables.ShouldDeepEqual(expected);
    }


    [Test]
    public void ShouldGenerateModelFromScripts3()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts3");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var bbbTable = new Table("bbbb", [
            new Column("id", "int", false, false, true),
            new Column("name", "string", false, false, false),
            new Column("logo", "string", true, false, false)
        ], ["id"]);
        var brandiTable = new Table("brandi", [
            new Column("id", "int", false, false, true),
            new Column("pipas", "bool", true, false, false),
            new Column("nom", "string", false, false, false),
            new Column("logo", "string", true, false, false)
        ], []);
        ImmutableList<Table> expected = [bbbTable, brandiTable];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts4()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts4");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var bbbTable = new Table("bbbb", [
            new Column("name", "string", false, false, false),
            new Column("lobo", "string", true, false, false),
            new Column("jiji", "int", false, false, false),
            new Column("tartuffe", "int", true, false, false)
        ], []);
        ImmutableList<Table> expected = [bbbTable];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts5()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts5");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var userProfile = new Table("user_profile", [
            new Column("id", "int", false, false, true),
            new Column("firstName", "string", false, false, false),
            new Column("lastName", "string", false, false, false),
            new Column("password", "string", false, false, false),
            new Column("algorithm", "int", false, false, false),
            new Column("balance", "decimal", false, false, false),
            new Column("salt", "string", false, false, false),
            new Column("disabled", "bool", false, false, false),
            new Column("groupId", "string", false, false, false),
            new Column("latitude", "decimal", true, false, false)
        ], ["id"]);
        var userGroup = new Table("user_group", [
            new Column("id", "string", false, false, false)
        ], ["id"]);
        var userRole = new Table("role", [
            new Column("id", "string", false, false, false)
        ], ["id"]);
        var userGroupRole = new Table("user_group_role", [
            new Column("groupId", "string", false, false, false),
            new Column("roleId", "int", false, false, false)
        ], ["groupId", "roleId"]);
        ImmutableList<Table> expected = [userRole, userGroup, userGroupRole, userProfile];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts6()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts6");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var tenant = new Table("tenant", [
            new Column("id", "int", false, false, true),
            new Column("name", "string", true, false, false),
            new Column("groupId", "int", false, false, false)
        ], ["id"]);
        var userGroup = new Table("lamorosso", [
            new Column("id", "int", false, true, false),
            new Column("name", "string", true, false, false)
        ], ["id"]);
        ImmutableList<Table> expected = [userGroup, tenant];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts7()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts7");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        ClassicAssert.AreEqual(8, actual.Tables.Count());
        ClassicAssert.AreEqual(2, actual.Tables.First(t => t.Name == "group_type").Columns.Count);
        ClassicAssert.AreEqual(8, actual.Tables.First(t => t.Name == "group_type_available_scope").Columns.Count);
        ClassicAssert.AreEqual(3, actual.Tables.First(t => t.Name == "role").Columns.Count);
        ClassicAssert.AreEqual(5, actual.Tables.First(t => t.Name == "user_group").Columns.Count);
        ClassicAssert.AreEqual(30, actual.Tables.First(t => t.Name == "user_profile").Columns.Count);
        ClassicAssert.AreEqual(2, actual.Tables.First(t => t.Name == "user_group_role").Columns.Count);
        ClassicAssert.AreEqual(6, actual.Tables.First(t => t.Name == "user_scope_access").Columns.Count);
        ClassicAssert.AreEqual(10, actual.Tables.First(t => t.Name == "user_grid_state").Columns.Count);
    }

    [Test]
    public void ShouldGenerateModelFromScripts8()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts8");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var contract = new Table("contract", [
            new Column("id", "int", false, false, true),
            new Column("code", "string", false, false, false),
            new Column("created_by", "string", false, false, false),
            new Column("creation_date", "DateTime", false, false, false),
            new Column("last_modified_by", "string", true, false, false),
            new Column("last_modification_date", "DateTime", true, false, false),
            new Column("pyjame", "int", true, false, false)
        ], ["id"]);
        ImmutableList<Table> expected = [contract];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts9()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts9");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var contract = new Table("contract", [
            new Column("id", "int", false, false, true),
            new Column("code", "string", false, false, false),
            new Column("title", "int", false, false, false),
            new Column("created_by", "string", true, false, false),
            new Column("creation_date", "DateTime", true, false, false),
            new Column("last_modified_by", "string", true, false, false),
            new Column("last_modification_date", "DateTime", true, false, false),
            new Column("country_id", "int", false, false, false)
        ], ["id"]);
        ImmutableList<Table> expected = [contract];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts10()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts10");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var contract = new Table("contract", [
            new Column("id", "string", false, false, false)
        ], []);

        var other = new Table("other", [
            new Column("id", "int", false, false, true),
            new Column("contract_id", "int", false, false, false)
        ], ["id"]);
        ImmutableList<Table> expected = [contract, other];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts11()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts11");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var tenantSaml = new Table("tenant_saml", [
            new Column("tenant_id", "string", false, false, false),
            new Column("is_enabled", "bool", false, false, false),
            new Column("identity_provider_metadata", "string", false, false, false),
            new Column("default_group_id", "int", true, false, false),
            new Column("default_culture_id", "string", true, false, false)
        ], ["tenant_id"]);

        ImmutableList<Table> expected = [tenantSaml];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts12()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts12");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var tenantSaml = new Table("tenant_saml", [
            new Column("new_tenant_id", "string", false, false, false),
            new Column("is_enabled", "bool", false, false, false),
            new Column("identity_provider_metadata", "string", false, false, false),
            new Column("default_group_id", "int", true, false, false),
            new Column("default_culture_id", "string", true, false, false)
        ], ["new_tenant_id"]);

        ImmutableList<Table> expected = [tenantSaml];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts13()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts13");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table = new Table("user_grid_state", [
            new Column("id", "int", false, false, true),
            new Column("filter_expression", "string", true, false, false),
            new Column("shared_view_id", "int", true, false, false),
            new Column("is_sharded", "bool", false, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts14()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts14");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table = new Table("user_grid_state", [
            new Column("id", "int", false, false, true),
            new Column("filter_expression", "string", true, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts15()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts15");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table = new Table("date_time_only", [
            new Column("id", "int", false, false, true),
            new Column("date", "DateOnly", true, false, false),
            new Column("time", "TimeOnly", true, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts16()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts16");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table = new Table("uuid_json_and_text_array", [
            new Column("id", "Guid", false, false, false),
            new Column("json", "JsonDocument", false, false, false),
            new Column("text_array", "ImmutableList<string>", true, false, false),
            new Column("vector", "Vector", false, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts17()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts17");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table = new Table("translation", [
            new Column("id", "Guid", false, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts18()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts18");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("id", "int", false, false, true),
            new Column("test", "DateTime", false, false, false)
        ], ["id"]);

        var table2 = new Table("table2", [
            new Column("id", "int", false, false, true),
            new Column("test", "DateTime", false, false, false)
        ], ["id"]);


        ImmutableList<Table> expected = [table1, table2];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts19()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts19");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("code", "string", false, false, false),
            new Column("test", "DateTime", false, false, false)
        ], ["code"]);

        ImmutableList<Table> expected = [table1];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts20()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts20");

        var (actual, _) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("code", "string", false, false, false),
            new Column("test", "DateTime", false, false, false)
        ], ["code"]);

        ImmutableList<Table> expected = [table1];
        actual.Tables.ShouldDeepEqual(expected);
    }

    [Test]
    public void ShouldGenerateModelFromScripts21()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts21");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("id", "int", false, false, true),
            new Column("test", "DateTime", false, false, false),
            new Column("name", "string", true, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table1];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldNotTreatDoubleDashInsideStringAsComment()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts22");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("id", "int", false, false, true),
            new Column("label", "string", false, false, false),
            new Column("description", "string", true, false, false),
            new Column("code", "string", true, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table1];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldIgnoreSchemaOfQualifiedTableName()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts23");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("id", "int", false, false, true),
            new Column("name", "string", false, false, false),
            new Column("document_id", "Guid", true, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table1];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldDropPrimaryKeyWhenOneOfItsColumnsIsDropped()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts24");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var signature = new Table("signature", [
            new Column("user_id", "string", false, false, false),
            new Column("file_id", "Guid", true, false, false)
        ], []);

        ImmutableList<Table> expected = [signature];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldSetPrimaryKeyColumnsNotNull()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts25");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var file = new Table("file", [
            new Column("name", "string", false, false, false),
            new Column("id", "Guid", false, false, false)
        ], ["id"]);
        var table1 = new Table("table1", [
            new Column("id", "string", false, false, false),
            new Column("name", "string", true, false, false)
        ], ["id"]);
        var table2 = new Table("table2", [
            new Column("code", "string", false, false, false)
        ], ["code"]);

        ImmutableList<Table> expected = [file, table1, table2];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldAddPrimaryKeyOfAddedColumn()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts26");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("name", "string", true, false, false),
            new Column("id", "int", false, false, true)
        ], ["id"]);
        var table2 = new Table("table2", [
            new Column("name", "string", true, false, false),
            new Column("code", "string", false, false, false)
        ], ["code"]);

        ImmutableList<Table> expected = [table1, table2];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldDropInlinePrimaryKeyWhateverTheCaseOfTheDroppedColumn()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts27");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("name", "string", true, false, false),
            new Column("Id", "int", true, false, false)
        ], []);

        ImmutableList<Table> expected = [table1];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldHandleAlterColumnUsingWithComma()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts28");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("message", "Json", true, false, false)
        ], []);

        var table2 = new Table("table2", [
            new Column("id", "int", true, false, false)
        ], []);

        ImmutableList<Table> expected = [table1, table2];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldContinueAfterAnInvalidStatement()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts29");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("id", "int", false, false, false),
            new Column("name", "string", true, false, false),
            new Column("description", "string", true, false, false)
        ], []);

        var table2 = new Table("table2", [
            new Column("id", "int", false, false, false)
        ], []);

        ImmutableList<Table> expected = [table1, table2];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.AreEqual(5, errors.Count);
        ClassicAssert.AreEqual(6, errors[0].Location.GetLineSpan().StartLinePosition.Line);
        ClassicAssert.AreEqual("Table unknown not found", errors[1].Message);
        ClassicAssert.AreEqual(10, errors[1].Location.GetLineSpan().StartLinePosition.Line);
        ClassicAssert.AreEqual("Column 'table1.missing' does not exist", errors[2].Message);
        ClassicAssert.AreEqual(12, errors[2].Location.GetLineSpan().StartLinePosition.Line);
        ClassicAssert.AreEqual(3, errors[2].Location.GetLineSpan().StartLinePosition.Character);
        ClassicAssert.AreEqual("Table table2 already exists", errors[3].Message);
        ClassicAssert.AreEqual(24, errors[3].Location.GetLineSpan().StartLinePosition.Line);
        ClassicAssert.AreEqual("Column 'table1.NAME' already exists", errors[4].Message);
        ClassicAssert.AreEqual(31, errors[4].Location.GetLineSpan().StartLinePosition.Line);
    }

    [Test]
    public void ShouldHandleArrayTypeWithLength()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts30");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("push_method", "ImmutableList<string>", true, false, false),
            new Column("tags", "ImmutableList<string>", true, false, false)
        ], []);

        ImmutableList<Table> expected = [table1];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldReadStatementsFollowingAnAddForeignKey()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts31");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("id", "int", false, false, true),
            new Column("table2_id", "int", true, false, false),
            new Column("name", "string", false, false, false)
        ], ["id"]);
        var table2 = new Table("table2", [
            new Column("id", "int", false, false, true)
        ], ["id"]);
        var table3 = new Table("table3", [
            new Column("id", "int", false, false, true),
            new Column("code", "string", true, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table1, table2, table3];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }

    [Test]
    public void ShouldReadCheckConstraints()
    {
        var testProjectDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../");
        var scriptsPath = Path.Combine(testProjectDirectory, "Scripts32");

        var (actual, errors) = DbSchemaReader.Read(scriptsPath, GetDirectoryContent(scriptsPath));

        var table1 = new Table("table1", [
            new Column("id", "int", false, false, true),
            new Column("status", "string", false, false, false),
            new Column("amount", "int", true, false, false),
            new Column("name", "string", true, false, false),
            new Column("code", "string", true, false, false)
        ], ["id"]);

        ImmutableList<Table> expected = [table1];
        actual.Tables.ShouldDeepEqual(expected);
        ClassicAssert.IsEmpty(errors);
    }
}
