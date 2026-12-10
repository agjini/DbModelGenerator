using System;
using System.Collections.Immutable;

namespace DbModelGenerator.Parser.Ast.Constraint;

// A CHECK constraint has no impact on the generated model: its expression is kept as is, without its columns
public class CheckConstraint : ColumnConstraint
{
    public CheckConstraint(string expression, string attributes)
    {
        Columns = ImmutableSortedSet.Create<string>(StringComparer.InvariantCultureIgnoreCase);
        Expression = expression;
        Attributes = attributes;
    }

    public sealed override ImmutableSortedSet<string> Columns { get; protected set; }

    public string Expression { get; }

    public string Attributes { get; }

    protected bool Equals(CheckConstraint other)
    {
        return Expression == other.Expression && Attributes == other.Attributes;
    }

    public override bool Equals(object obj)
    {
        if (ReferenceEquals(null, obj)) return false;
        if (ReferenceEquals(this, obj)) return true;
        if (obj.GetType() != GetType()) return false;
        return Equals((CheckConstraint) obj);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            return ((Expression != null ? Expression.GetHashCode() : 0) * 397) ^
                   (Attributes != null ? Attributes.GetHashCode() : 0);
        }
    }
}
