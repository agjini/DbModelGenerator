using System.Collections.Immutable;

namespace DbModelGenerator;

public sealed class Table(string name, ImmutableList<Column> columns, ImmutableSortedSet<string> primaryKeys)
{
    public string Name { get; } = name;
    public ImmutableList<Column> Columns { get; } = columns;
    public ImmutableSortedSet<string> PrimaryKeys { get; } = primaryKeys;

    public bool IsPrimaryKey(string column)
    {
        return PrimaryKeys.Contains(column);
    }

    public override string ToString()
    {
        return Name;
    }
}