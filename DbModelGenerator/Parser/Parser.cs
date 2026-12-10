using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using DbModelGenerator.Parser.Ast;
using DbModelGenerator.Parser.Ast.Alter;
using DbModelGenerator.Parser.Ast.Constraint;
using DbModelGenerator.Parser.Ast.Create;
using Sprache;

namespace DbModelGenerator.Parser;

public static class Parser
{
    private static readonly Parser<char> SeparatorChar =
        Parse.Chars("()@,;:\\/[]?{} \t\n");

    private static readonly Parser<char> ControlChar =
        Parse.Char(char.IsControl, "Control character");

    private static readonly Parser<char> TokenChar =
        Parse.AnyChar
            .Except(SeparatorChar)
            .Except(ControlChar);

    private static readonly Parser<string> Token =
        TokenChar.AtLeastOnce().Text().Token();

    private static readonly Parser<string> IdentifierName =
        from i in Parse.Regex(new Regex(@"\w+", RegexOptions.IgnoreCase)).Token()
        where i.ToUpperInvariant() != "PRIMARY"
              && i.ToUpperInvariant() != "UNIQUE"
              && i.ToUpperInvariant() != "CONSTRAINT"
              && i.ToUpperInvariant() != "FOREIGN"
              && i.ToUpperInvariant() != "CHECK"
              && i.ToUpperInvariant() != "TABLE"
              && i.ToUpperInvariant() != "COLUMN"
              && i.ToUpperInvariant() != "IF"
              && i.ToUpperInvariant() != "EXISTS"
        select i;

    private static readonly Parser<string> SimpleQuoteDelimitedIdentifierName =
        from o in Parse.Char('\'')
        from i in Parse.Regex(new Regex(@"\w+", RegexOptions.IgnoreCase))
        from c in Parse.Char('\'')
        select i;

    private static readonly Parser<string> DoubleQuoteDelimitedIdentifierName =
        from o in Parse.Char('"')
        from i in Parse.Regex(new Regex(@"\w+", RegexOptions.IgnoreCase))
        from c in Parse.Char('"')
        select i;

    private static readonly Parser<string> Identifier =
        from i in IdentifierName
            .Or(SimpleQuoteDelimitedIdentifierName)
            .Or(DoubleQuoteDelimitedIdentifierName)
            .Token()
        select i;

    // The schema of a qualified name (schema.table) is ignored: tables are grouped by script directory
    private static readonly Parser<string> TableName =
        from schema in Identifier.Then(s => Parse.Char('.').Token().Return(s)).Optional()
        from table in Identifier
        select table;

    // Inside parentheses, ',' separates the items (e.g. REFERENCES t (a, b)) and does not end the expression
    private static readonly Parser<string> Expression =
        from open in Parse.Char('(')
        from items in Parse.Ref(() => ExpressionOrLiteral)
            .DelimitedBy(Parse.Char(',').Token())
        from close in Parse.Char(')')
        select open + string.Join(", ", items) + close;

    private static readonly Parser<string> ExpressionOrLiteral =
        from attributes in Expression
            .Or(Token)
            .Many()
        select string.Join(" ", attributes);

    private static readonly Parser<string> Attributes =
        from leading in Parse.WhiteSpace.Many()
        from constraintIdentifier in ConstraintIdentifier.Optional()
        from attributes in ExpressionOrLiteral
        from trailing in Parse.WhiteSpace.Many()
        select string.Join(" ", attributes);

    private static readonly Parser<string> TypeInfo =
        from leading in Parse.WhiteSpace.Many()
        from openParenthesis in Parse.Char('(')
        from innerLeading in Parse.WhiteSpace.Many()
        from info in Parse.Regex(new Regex("[^)]+", RegexOptions.IgnoreCase))
        from innerTrailing in Parse.WhiteSpace.Many()
        from _ in Parse.WhiteSpace.Many()
        from closeParenthesis in Parse.Char(')')
        from trailing in Parse.WhiteSpace.Many()
        select info;

    private static readonly Parser<string> Type =
        from type in Parse.Regex(new Regex(@"[\w\[\]]+", RegexOptions.IgnoreCase))
        from info in TypeInfo.Optional()
        from array in Parse.Regex(new Regex(@"(\[\d*\])+")).Token().Optional()
        select type + array.GetOrElse("");

    public static readonly Parser<ColumnDefinition> ColumnDefinition =
        from identifier in Identifier
        from type in Type
        from a in Attributes.Optional()
        select new ColumnDefinition(identifier, type, a.GetOrDefault());

    private static readonly Parser<string> ConstraintIdentifier =
        from add in Parse.IgnoreCase("CONSTRAINT").Token()
        from ifExists in IfExists.Optional()
        from identifier in Identifier
        select identifier;

    public static readonly Parser<PrimaryKeyConstraint> PrimaryKeyConstraint =
        from type in Parse.Regex(new Regex(@"PRIMARY\s+KEY", RegexOptions.IgnoreCase)).Token()
        from open in Parse.Char('(').Token()
        from columns in Identifier.DelimitedBy(Parse.Char(',').Token())
        from close in Parse.Char(')').Token()
        select new PrimaryKeyConstraint(columns.Select(c => c.ToUpperInvariant())
            .ToImmutableSortedSet(StringComparer.InvariantCultureIgnoreCase));

    private static readonly Parser<UniqueConstraint> UniqueConstraint =
        from type in Parse.IgnoreCase("UNIQUE").Token()
        from open in Parse.Char('(').Token()
        from columns in Identifier.DelimitedBy(Parse.Char(',').Token())
        from close in Parse.Char(')').Token()
        select new UniqueConstraint(columns.ToImmutableSortedSet(StringComparer.InvariantCultureIgnoreCase));

    private static readonly Parser<ForeignKeyConstraint> ForeignKeyConstraint =
        from type in Parse.Regex(new Regex(@"FOREIGN\s+KEY", RegexOptions.IgnoreCase))
        from separator in Parse.WhiteSpace.Many()
        from open in Parse.Char('(')
        from separator2 in Parse.WhiteSpace.Many()
        from columns in Identifier.DelimitedBy(Parse.Char(','))
        from separator3 in Parse.WhiteSpace.Many()
        from close in Parse.Char(')')
        from separator4 in Parse.WhiteSpace.Many()
        from attributes in Attributes.Optional()
        select new ForeignKeyConstraint(columns.ToImmutableSortedSet(StringComparer.InvariantCultureIgnoreCase),
            attributes.GetOrDefault() ?? "");

    // The expression is parsed as a whole, so that its ',' and quoted strings do not end the constraint
    private static readonly Parser<CheckConstraint> CheckConstraint =
        from type in Parse.IgnoreCase("CHECK").Token()
        from expression in Parse.Ref(() => ParenthesizedExpression)
        from attributes in Attributes.Optional()
        select new CheckConstraint(expression, attributes.GetOrDefault() ?? "");

    private static readonly Parser<ColumnConstraint> ColumnConstraint =
        from c in PrimaryKeyConstraint
            .Or<ColumnConstraint>(UniqueConstraint)
            .Or(ForeignKeyConstraint)
            .Or(CheckConstraint)
        select c;

    private static readonly Parser<ConstraintDefinition> ConstraintDefinition =
        from identifier in ConstraintIdentifier.Optional()
        from separator in Parse.WhiteSpace.Many()
        from c in ColumnConstraint
        select new ConstraintDefinition(identifier.ToOption(), c);

    public static readonly Parser<AddColumn> AddColumn =
        from add in Parse.IgnoreCase("ADD").Token()
        from column in Parse.IgnoreCase("COLUMN").Token().Optional()
        from ifNotExists in IfNotExists.Optional()
        from columnDefinition in ColumnDefinition
        select new AddColumn(columnDefinition, ifNotExists.IsDefined);

    public static readonly Parser<RenameColumn> RenameColumn =
        from action in Parse.IgnoreCase("RENAME").Token()
        from column in Parse.IgnoreCase("COLUMN").Token()
        from identifier in Identifier.Token()
        from to in Parse.IgnoreCase("TO").Token()
        from newName in Identifier
        select new RenameColumn(identifier, newName);

    private static readonly Parser<RenameTable> RenameTable =
        from action in Parse.IgnoreCase("RENAME").Token()
        from to in Parse.IgnoreCase("TO").Token()
        from newName in Identifier
        select new RenameTable(newName);

    private static readonly Parser<bool> IfExists =
        from i in Parse.IgnoreCase("IF").Token()
        from e in Parse.IgnoreCase("EXISTS").Token()
        select true;

    private static readonly Parser<bool> IfNotExists =
        from i in Parse.IgnoreCase("IF").Token()
        from n in Parse.IgnoreCase("NOT").Token()
        from e in Parse.IgnoreCase("EXISTS").Token()
        select true;

    public static readonly Parser<DropColumn> DropColumn =
        from action in Parse.IgnoreCase("DROP").Token()
        from column in Parse.IgnoreCase("COLUMN").Token().Optional()
        from ifExists in IfExists.Optional()
        from identifier in Identifier.Text()
        select new DropColumn(identifier);

    // A parenthesized group, in which ',' and ';' do not end the expression (e.g. function arguments)
    private static readonly Parser<string> ParenthesizedExpression =
        from open in Parse.Char('(')
        from content in Parse.Regex(new Regex("[^()']+"))
            .Or(Parse.Ref(() => QuotedString))
            .Or(Parse.Ref(() => ParenthesizedExpression))
            .Many()
        from close in Parse.Char(')')
        select open + string.Concat(content) + close;

    // An expression that ends at the first ',' or ';' outside of parentheses and quoted strings
    private static readonly Parser<string> AlterColumnExpression =
        from parts in Parse.Regex(new Regex("[^,;()']+"))
            .Or(Parse.Ref(() => QuotedString))
            .Or(ParenthesizedExpression)
            .Many()
        select string.Concat(parts);

    private static readonly Parser<string> AlterColumnUsing =
        from u in Parse.IgnoreCase("USING").Token()
        from expression in AlterColumnExpression
        select expression;

    private static readonly Parser<AlterColumnAction> AlterColumnTypeAction =
        from t in Parse.IgnoreCase("TYPE").Token()
        from type in Type
        from usingExpression in AlterColumnUsing.Optional()
        select AlterColumnAction.AlterType(type);

    // ALTER COLUMN actions that have no impact on the generated model
    private static readonly Parser<AlterColumnAction> AlterColumnDiscardedAction =
        from action in Parse.Regex(new Regex(@"DROP\s+DEFAULT", RegexOptions.IgnoreCase))
            .Or(Parse.Regex(new Regex(@"SET\s+DEFAULT\b", RegexOptions.IgnoreCase)))
            .Token()
        from rest in AlterColumnExpression
        select AlterColumnAction.Discarded();

    private static readonly Parser<AlterColumnAction> AlterColumnNullAction =
        from action in Parse.IgnoreCase("SET")
            .Or(Parse.IgnoreCase("DROP"))
            .Token()
            .Text()
        from not in Parse.IgnoreCase("NOT").Token()
        from n in Parse.IgnoreCase("NULL").Token()
        select action.ToUpperInvariant().Equals("SET")
            ? AlterColumnAction.SetNotNull()
            : AlterColumnAction.DropNotNull();
    
    private static readonly Parser<AlterColumn> AlterColumn =
        from alter in Parse.IgnoreCase("ALTER").Token()
        from column in Parse.IgnoreCase("COLUMN").Token().Optional()
        from identifier in Identifier.Token()
        from action in AlterColumnNullAction
            .Or(AlterColumnTypeAction)
            .Or(AlterColumnDiscardedAction)
        select new AlterColumn(identifier, action);

    private static readonly Parser<AddConstraint> AddConstraint =
        from a in Parse.IgnoreCase("ADD").Token()
        from c in ConstraintDefinition
        select new AddConstraint(c);

    private static readonly Parser<DropConstraint> DropConstraint =
        from a in Parse.IgnoreCase("DROP").Token()
        from identifier in ConstraintIdentifier
        select new DropConstraint(identifier);

    private static readonly Parser<DdlAlterTableStatement> DdlAlterTableStatement =
        from c in DropColumn
            .Or<DdlAlterTableStatement>(RenameColumn)
            .Or(AddColumn)
            .Or(RenameTable)
            .Or(AlterColumn)
            .Or(AddConstraint)
            .Or(DropConstraint)
        select c;

    private static readonly Parser<CreateTableStatement> CreateTableStatement =
        from c in ConstraintDefinition
            .Or<CreateTableStatement>(ColumnDefinition)
        select c;

    public static readonly Parser<CreateTable> CreateTable =
        from action in Parse.IgnoreCase("CREATE")
        from separator in Parse.WhiteSpace.Many()
        from column in Parse.IgnoreCase("TABLE")
        from ifNotExists in IfNotExists.Optional()
        from separator1 in Parse.WhiteSpace.Many()
        from table in TableName
        from separator2 in Parse.WhiteSpace.Many()
        from open in Parse.Char('(')
        from separator3 in Parse.WhiteSpace.Many()
        from statements in CreateTableStatement.DelimitedBy(Parse.Char(',').Token())
        from separator5 in Parse.WhiteSpace.Many()
        from close in Parse.Char(')')
        from separator6 in Parse.WhiteSpace.Many()
        let columnDefinitions = statements.OfType<ColumnDefinition>()
        let constraints = statements.OfType<ConstraintDefinition>()
        select new CreateTable([.. columnDefinitions], [.. constraints], table, ifNotExists.IsDefined);

    public static readonly Parser<AlterTable> AlterTable =
        from action in Parse.IgnoreCase("ALTER").Token()
        from column in Parse.IgnoreCase("TABLE").Token()
        from ifExists in IfExists.Optional()
        from table in TableName.Token()
        from ddlAlterTableStatements in DdlAlterTableStatement.DelimitedBy(Parse.Char(','))
        select new AlterTable(table, ddlAlterTableStatements.ToImmutableList());

    private static readonly Parser<DropTable> DropTable =
        from action in Parse.IgnoreCase("DROP").Token()
        from column in Parse.IgnoreCase("TABLE").Token()
        from ifExists in IfExists.Optional()
        from table in TableName.Token()
        select new DropTable(table);

    private static readonly Parser<DdlTableStatement> DdlTableStatement =
        from c in CreateTable
            .Or<DdlTableStatement>(AlterTable)
            .Or(DropTable)
        from separator2 in Parse.WhiteSpace.Many()
        select c;

    private static readonly Parser<string> DdlTableStatementKeyword =
        Parse.Regex(new Regex(@"(CREATE|ALTER|DROP)\s+TABLE\b", RegexOptions.IgnoreCase));

    private static readonly Parser<string> DollarQuotedString =
        from tag in Parse.Regex(new Regex(@"\$\w*\$"))
        from body in Parse.AnyChar.Except(Parse.String(tag)).Many().Text()
        from endTag in Parse.String(tag)
        select body;

    private static readonly Parser<string> QuotedString =
        Parse.Regex(new Regex("'(?:[^']|'')*'"));

    // Any statement that is not a table DDL (CREATE INDEX, DROP SEQUENCE, CREATE FUNCTION, ...).
    // Quoted strings are consumed as a whole so that their ';' do not end the statement.
    private static readonly Parser<string> NonDdlTableStatement =
        from notDdl in DdlTableStatementKeyword.Not()
        from _ in Parse.Regex(new Regex("[^;'$]+"))
            .Or(QuotedString)
            .Or(DollarQuotedString)
            .Or(Parse.Char('$').Once().Text())
            .Many()
        select "";

    private static readonly Regex DdlTableStatementStart =
        new(@"\b(CREATE|ALTER|DROP)\s+TABLE\b", RegexOptions.IgnoreCase);

    // DDL statements found inside a DO block are applied unconditionally (IF/ELSE branches are not evaluated)
    private static ImmutableList<DdlTableStatement> ParseDoBlockBody(string body) =>
    [
        .. DdlTableStatementStart.Matches(body)
            .Cast<Match>()
            .Select(m =>
            {
                var end = body.IndexOf(';', m.Index);
                return body.Substring(m.Index, (end == -1 ? body.Length : end) - m.Index);
            })
            .Select(statement => DdlTableStatement.Token().End().Parse(statement))
    ];

    private static readonly Parser<ImmutableList<DdlTableStatement>> DoBlock =
        from d in Parse.IgnoreCase("DO")
        from separator in Parse.WhiteSpace.AtLeastOnce()
        from tag in Parse.Regex(new Regex(@"\$\w*\$"))
        from body in Parse.AnyChar.Except(Parse.String(tag)).Many().Text()
        from endTag in Parse.String(tag)
        from language in Parse.IgnoreCase("LANGUAGE").Token()
            .Then(_ => Identifier.Token())
            .Optional()
        select ParseDoBlockBody(body);

    // A single statement, without its ending ';'
    public static readonly Parser<ImmutableList<DdlTableStatement>> Statement =
        from leading in Parse.WhiteSpace.Many()
        from statement in DdlTableStatement
            .Or<object>(DoBlock)
            .Or(NonDdlTableStatement)
        from trailing in Parse.WhiteSpace.Many().End()
        select statement switch
        {
            DdlTableStatement s => [s],
            ImmutableList<DdlTableStatement> doBlockStatements => doBlockStatements,
            _ => ImmutableList<DdlTableStatement>.Empty
        };

    private static readonly Regex QuotedStringOrStatementEnd =
        new(@"'(?:[^']|'')*'|\$(?<tag>\w*)\$[\s\S]*?\$\k<tag>\$|;");

    // Splits a script on the ';' that are not inside a quoted string, returning each statement with its start offset
    public static ImmutableList<(int Offset, string Text)> SplitStatements(string content)
    {
        var statements = ImmutableList.CreateBuilder<(int, string)>();
        var start = 0;
        foreach (Match m in QuotedStringOrStatementEnd.Matches(content))
        {
            if (m.Value != ";")
            {
                continue;
            }

            statements.Add((start, content.Substring(start, m.Index - start)));
            start = m.Index + 1;
        }

        statements.Add((start, content.Substring(start)));
        return statements.ToImmutable();
    }
}