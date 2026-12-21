using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using DbModelGenerator.Parser.Ast;
using DbModelGenerator.Parser.Ast.Alter;
using DbModelGenerator.Parser.Ast.Constraint;
using DbModelGenerator.Parser.Ast.Create;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Sprache;

namespace DbModelGenerator;

public static class DbSchemaReader
{
    public static (Schema, ImmutableList<SqlParserException>) Read(string scriptDirectory,
        IEnumerable<InputFile> allSqlFilesContent, ParameterType? jsonb = null)
    {
        var jsonbType = jsonb ?? ParameterType.DefaultJsonb;
        var tables =
            new SortedDictionary<string, ColumnsCollection>(StringComparer.InvariantCultureIgnoreCase);

        var parserExceptions = ImmutableList.CreateBuilder<SqlParserException>();

        foreach (var inputSqlFile in allSqlFilesContent.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase))
        {
            var content = IgnoreComments(inputSqlFile.Content);

            var statements =
                GetDdlTableStatements(GetFilePath(scriptDirectory, inputSqlFile), content, parserExceptions);

            foreach (var (ddlTableStatement, location) in statements)
            {
                // A statement that cannot be applied (unknown table or column, ...) is reported and skipped
                try
                {
                    ApplyStatement(tables, ddlTableStatement, jsonbType);
                }
                catch (ArgumentException e)
                {
                    parserExceptions.Add(new SqlParserException(location, e.Message));
                }
            }
        }

        return (new Schema(scriptDirectory, tables
            .Select(e => new Table(e.Key, e.Value.Columns.ToImmutableList(), e.Value.GetPrimaryKeys()))
            .ToImmutableList()), parserExceptions.ToImmutable());
    }

    private static void ApplyStatement(SortedDictionary<string, ColumnsCollection> tables,
        DdlTableStatement ddlTableStatement, ParameterType jsonb)
    {
        switch (ddlTableStatement)
        {
            case CreateTable a:
                if (tables.ContainsKey(a.Table))
                {
                    if (a.IfNotExists)
                    {
                        break;
                    }

                    throw new ArgumentException($"Table {a.Table} already exists");
                }

                tables.Add(a.Table, new ColumnsCollection(a.ColumnDefinitions, a.ConstraintDefinitions, jsonb));
                break;
            case AlterTable a:
                if (!tables.TryGetValue(a.Table, out var table))
                {
                    throw new ArgumentException($"Table {a.Table} not found");
                }

                var (newTableName, newColumns) = AlterColumns(table, a);
                tables.Remove(a.Table);
                tables[newTableName] = newColumns;
                break;
            case DropTable a:
                tables.Remove(a.Table);
                break;
        }
    }

    private static string GetFilePath(string scriptDirectory, InputFile inputSqlFile) =>
        scriptDirectory != inputSqlFile.Path ? $"{scriptDirectory}/{inputSqlFile.Path}" : inputSqlFile.Path;

    // Each statement is returned with the location of its start, to report the errors raised when applying it
    private static ImmutableList<(DdlTableStatement, Location)> GetDdlTableStatements(string filePath,
        string content, ImmutableList<SqlParserException>.Builder parsingExceptions)
    {
        // Each statement is parsed on its own, so that an unparsable statement does not prevent reading the next ones
        return
        [
            .. Parser.Parser.SplitStatements(content).SelectMany(statement =>
            {
                try
                {
                    var leadingWhiteSpaces = statement.Text.Length - statement.Text.TrimStart().Length;
                    var location = CreateLocation(filePath,
                        GetPosition(content, statement.Offset + leadingWhiteSpaces, new Position(0, 1, 1)));
                    return Parser.Parser.Statement.Parse(statement.Text).Select(s => (s, location));
                }
                catch (ParseException pe)
                {
                    parsingExceptions.Add(new SqlParserException(
                        CreateLocation(filePath, GetPosition(content, statement.Offset, pe.Position)), pe.Message));
                    return [];
                }
            })
        ];
    }

    private static Location CreateLocation(string filePath, (int Line, int Column) position) =>
        Location.Create(filePath, default,
            new LinePositionSpan(new LinePosition(position.Line - 1, position.Column),
                new LinePosition(position.Line - 1, position.Column)));

    // Converts a position relative to a statement into a position in the whole script (1-based line and column)
    private static (int Line, int Column) GetPosition(string content, int statementOffset, Position position)
    {
        var statementLine = 1 + content.Take(statementOffset).Count(c => c == '\n');
        var lastLineBreak = statementOffset == 0 ? -1 : content.LastIndexOf('\n', statementOffset - 1);
        var statementColumn = statementOffset - lastLineBreak;

        return position.Line == 1
            ? (statementLine, statementColumn + position.Column - 1)
            : (statementLine + position.Line - 1, position.Column);
    }

    // Quoted strings are matched first so that a '--' inside them is not taken for a comment.
    // Line breaks are kept so that parsing errors report the right line.
    private static readonly Regex QuotedStringOrComment =
        new(@"'(?:[^']|'')*'|\$(?<tag>\w*)\$[\s\S]*?\$\k<tag>\$|--[^\n]*");

    private static string IgnoreComments(string content) =>
        QuotedStringOrComment.Replace(content, m => m.Value.StartsWith("--") ? "" : m.Value);

    private static (string, ColumnsCollection) AlterColumns(ColumnsCollection columns, AlterTable alterTable)
    {
        var table = alterTable.Table;

        foreach (var alterTableStatement in alterTable.DdlAlterTableStatements)
        {
            switch (alterTableStatement)
            {
                case AddColumn a:
                    if (columns.Contains(a.Column))
                    {
                        if (a.IfNotExists)
                        {
                            break;
                        }

                        throw new ArgumentException($"Column '{table}.{a.Column}' already exists");
                    }

                    columns.Add(a.ColumnDefinition);

                    break;
                case DropColumn d:
                    if (!columns.Remove(d.Column))
                    {
                        throw new ArgumentException($"Column '{alterTable.Table}.{d.Column}' does not exist");
                    }

                    break;
                case AlterColumn a:
                    if (!columns.Alter(a.Column, a.AlterColumnAction))
                    {
                        throw new ArgumentException($"Column '{alterTable.Table}.{a.Column}' does not exist");
                    }

                    break;
                case RenameColumn r:
                    if (!columns.Rename(r.Column, r.NewName))
                    {
                        throw new ArgumentException($"Column '{alterTable.Table}.{r.Column}' does not exist");
                    }

                    break;
                case RenameTable r:
                    table = r.NewName;

                    break;
                case AddConstraint a:
                    if (a.ConstraintDefinition.ColumnConstraint is PrimaryKeyConstraint _)
                    {
                        columns.AddConstraint(a.ConstraintDefinition);
                    }

                    break;
                case DropConstraint d:
                    columns.DropConstraint(table, d.Identifier);

                    break;
            }
        }

        return (table, columns);
    }
}