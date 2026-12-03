using DbModelGenerator.Parser.Ast.Create;

namespace DbModelGenerator.Parser.Ast.Alter;

public sealed class AddColumn : DdlAlterTableStatement
{
    public AddColumn(ColumnDefinition columnDefinition, bool ifNotExists = false)
    {
        ColumnDefinition = columnDefinition;
        IfNotExists = ifNotExists;
    }

    public string Column => ColumnDefinition.Identifier;
    public ColumnDefinition ColumnDefinition { get; }

    // ADD COLUMN IF NOT EXISTS: the action is ignored when the column already exists
    public bool IfNotExists { get; }
}