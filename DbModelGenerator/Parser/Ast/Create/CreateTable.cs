using System.Collections.Immutable;

namespace DbModelGenerator.Parser.Ast.Create;

public sealed class CreateTable : DdlTableStatement
{
    public CreateTable(ImmutableList<ColumnDefinition> columnDefinitions,
        ImmutableList<ConstraintDefinition> constraintDefinitions,
        string table,
        bool ifNotExists = false)
    {
        ColumnDefinitions = columnDefinitions;
        ConstraintDefinitions = constraintDefinitions;
        Table = table;
        IfNotExists = ifNotExists;
    }

    public ImmutableList<ColumnDefinition> ColumnDefinitions { get; }
    public ImmutableList<ConstraintDefinition> ConstraintDefinitions { get; }
    public override string Table { get; }

    // CREATE TABLE IF NOT EXISTS: the statement is ignored when the table already exists
    public bool IfNotExists { get; }
}