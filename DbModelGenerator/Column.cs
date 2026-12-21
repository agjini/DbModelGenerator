using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;

namespace DbModelGenerator;

public static class ColumnParser
{
    public static string GetUsing(ImmutableList<Column> columns, ParameterType jsonb)
    {
        var usings = ImmutableList.Create<string>();
        if (columns.Any(column => column.RequiresSystemUsing()))
        {
            usings = usings.Add("using System;");
        }

        if (columns.Any(column => column.RequiresImmutableUsing()))
        {
            usings = usings.Add("using System.Collections.Immutable;");
        }

        if (columns.Any(column => column.RequiresPgVectorUsing()))
        {
            usings = usings.Add("using Pgvector;");
        }

        if (columns.Any(column => column.RequiresUsingJson(jsonb)))
        {
            usings = usings.Add($"using {jsonb.Library};");
        }

        return usings.Any() ? $"{string.Join("\n", usings)}\n" : string.Empty;
    }

    private static bool IsArrayType(string dataType)
    {
        var regex = new Regex(@"(\[(?:\d)*\])+");
        return regex.IsMatch(dataType);
    }

    public static string ParseType(string datatype, ParameterType jsonb)
    {
        var type = ParseGenericType(datatype, jsonb);

        return !IsArrayType(datatype) ? type : $"ImmutableList<{type}>";
    }

    private static string ParseGenericType(string datatype, ParameterType jsonb)
    {
        var match = Regex.Match(datatype, @"(\w+).*(\[(?:\d)*\])*");
        var value = match.Groups[1].Value.ToLower();

        switch (value)
        {
            case "jsonb":
                return jsonb.Type;

            case "serial":
            case "int":
            case "integer":
                return "int";

            case "tinyint":
                return "byte";

            case "binary":
            case "varbinary":
            case "blob":
                return "byte[]";

            case "smallint":
            case "smallserial":
                return "short";

            case "bigserial":
            case "bigint":
                return "long";

            case "real":
            case "numeric":
            case "decimal":
            case "double precision":
            case "money":
                return "decimal";

            case "uuid":
            case "uniqueidentifier":
                return "Guid";

            case "date":
                return "DateOnly";
            case "time":
                return "TimeOnly";
            case "timestamp":
            case "datetime":
                return "DateTime";

            case "bit":
            case "boolean":
                return "bool";

            case "vector":
                return "Vector";

            default:
                return "string";
        }
    }
}

public sealed class Column
{
    public Column(string name, string type, bool isNullable, bool isAutoIncrementByDefinition,
        bool isAutoIncrementByType)
    {
        Name = name;
        Type = type;
        IsNullable = isNullable;
        IsAutoIncrementByDefinition = isAutoIncrementByDefinition;
        IsAutoIncrementByType = isAutoIncrementByType;
    }

    public string Name { get; }
    public string Type { get; }
    public bool IsNullable { get; }
    public bool IsAutoIncrementByDefinition { get; }
    public bool IsAutoIncrementByType { get; }

    public bool IsAutoIncrement => IsAutoIncrementByDefinition || IsAutoIncrementByType;

    public string TypeAsString()
    {
        var n = IsNullable || IsAutoIncrement ? "?" : "";
        return $"{Type}{n}";
    }

    private const string ImmutableListPrefix = "ImmutableList<";

    // The type of the elements for an array column, the type itself otherwise
    private string ElementType =>
        Type.StartsWith(ImmutableListPrefix) ? Type.Substring(ImmutableListPrefix.Length).TrimEnd('>') : Type;

    public bool RequiresSystemUsing()
    {
        return ElementType.Equals("Guid") || ElementType.Equals("DateTime") || ElementType.Equals("TimeOnly") ||
               ElementType.Equals("DateOnly");
    }

    public bool RequiresImmutableUsing()
    {
        return Type.StartsWith(ImmutableListPrefix);
    }

    public bool RequiresPgVectorUsing()
    {
        return ElementType.Equals("Vector");
    }

    public bool RequiresUsingJson(ParameterType jsonb)
    {
        return ElementType.Equals(jsonb.Type);
    }

    public override string ToString()
    {
        return Name;
    }
}