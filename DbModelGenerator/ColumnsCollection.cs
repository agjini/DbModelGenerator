using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using DbModelGenerator.Parser.Ast.Alter;
using DbModelGenerator.Parser.Ast.Constraint;
using DbModelGenerator.Parser.Ast.Create;

namespace DbModelGenerator;

public sealed class ColumnsCollection
{
    private readonly ParameterType _jsonb;

    public ColumnsCollection(ImmutableList<ColumnDefinition> columnDefinitions,
        ImmutableList<ConstraintDefinition> constraintDefinitions, ParameterType jsonb)
    {
        _jsonb = jsonb;
        Columns = [];
        Constraints = [];

        foreach (var columnDefinition in columnDefinitions)
        {
            Add(columnDefinition);
        }

        foreach (var constraintDefinition in constraintDefinitions)
        {
            AddConstraint(constraintDefinition);
        }
    }

    private static readonly Regex InlinePrimaryKey = new(@"PRIMARY\s+KEY", RegexOptions.IgnoreCase);

    public List<Column> Columns { get; }

    private List<ConstraintDefinition> Constraints { get; }

    public bool Remove(string column)
    {
        var index = GetIndex(column);
        if (index == -1)
        {
            return false;
        }

        // As in PostgreSQL, dropping a column drops every constraint involving it
        Constraints.RemoveAll(c => c.ColumnConstraint.Columns.Contains(column));
        Columns.RemoveAt(index);
        return true;
    }

    public bool Rename(string column, string newName)
    {
        foreach (var constraintDefinition in Constraints)
        {
            constraintDefinition.ColumnConstraint.RenameColumn(column, newName);
        }

        var index = GetIndex(column);
        if (index == -1)
        {
            return false;
        }

        var existingColumn = Columns[index];
        Columns[index] = new Column(newName, existingColumn.Type, existingColumn.IsNullable,
            existingColumn.IsAutoIncrementByDefinition,
            existingColumn.IsAutoIncrementByType);
        return true;
    }

    public void Add(ColumnDefinition columnDefinition)
    {
        Columns.Add(columnDefinition.ToColumn(_jsonb));

        if (InlinePrimaryKey.IsMatch(columnDefinition.Attributes))
        {
            AddConstraint(new ConstraintDefinition(Option<string>.None(),
                new PrimaryKeyConstraint(ImmutableSortedSet.Create(StringComparer.InvariantCultureIgnoreCase,
                    columnDefinition.Identifier))));
        }
    }

    public ImmutableSortedSet<string> GetPrimaryKeys()
    {
        return Columns
            .Select(c => c.Name)
            .Where(IsPrimaryKey)
            .ToImmutableSortedSet(StringComparer.InvariantCultureIgnoreCase);
    }

    private bool IsPrimaryKey(string columnName)
    {
        var index = GetIndex(columnName);
        if (index == -1)
        {
            return false;
        }

        var column = Columns[index];
        return Constraints.Exists(c =>
        {
            if (c.ColumnConstraint is PrimaryKeyConstraint constraint)
            {
                return constraint.Columns.Contains(column.Name);
            }

            return false;
        });
    }

    public bool Alter(string column, AlterColumnAction alterColumnAction)
    {
        var index = GetIndex(column);
        if (index == -1)
        {
            return false;
        }

        var previous = Columns[index];
        var type = previous.Type;
        var isNullable = previous.IsNullable;
        var isAutoIncrementByType = previous.IsAutoIncrementByType;
        switch (alterColumnAction)
        {
            case DropNotNull _:
                isNullable = true;
                break;
            case SetNotNull _:
                isNullable = false;
                break;
            case AlterType a:
                isAutoIncrementByType = a.Type.ToUpperInvariant().Equals("SERIAL") ||
                                        a.Type.ToUpperInvariant().Equals("BIGSERIAL");

                type = ColumnParser.ParseType(a.Type, _jsonb);
                break;
        }

        Columns[index] = new Column(previous.Name, type, isNullable,
            previous.IsAutoIncrementByDefinition, isAutoIncrementByType);
        return true;
    }

    public bool Contains(string column) => GetIndex(column) != -1;

    private int GetIndex(string column)
    {
        return Columns.FindIndex(c => string.Equals(c.Name, column, StringComparison.OrdinalIgnoreCase));
    }

    public void DropConstraint(string table, string identifier)
    {
        var index = Constraints.FindIndex(c =>
        {
            var name = GetNameOrInfer(table, c);
            return name.Equals(identifier, StringComparison.InvariantCultureIgnoreCase);
        });
        if (index == -1)
        {
            return;
        }

        Constraints.RemoveAt(index);
    }

    private static string GetNameOrInfer(string table, ConstraintDefinition constraint)
    {
        if (!constraint.Identifier.IsEmpty)
        {
            return constraint.Identifier.Get();
        }

        switch (constraint.ColumnConstraint)
        {
            case PrimaryKeyConstraint p:
                return $"{table}_{string.Join("_", p.Columns)}_pkey";
        }

        return "undefined";
    }

    public void AddConstraint(ConstraintDefinition constraintDefinition)
    {
        Constraints.Add(constraintDefinition);

        // As in PostgreSQL, the columns of a primary key are implicitly NOT NULL
        if (constraintDefinition.ColumnConstraint is PrimaryKeyConstraint primaryKey)
        {
            foreach (var column in primaryKey.Columns)
            {
                Alter(column, AlterColumnAction.SetNotNull());
            }
        }
    }
}