using System.Text;

namespace BeefConstruct
{
    public interface IGenericParameter : IGenericArgument
    {
        StringBuilder WriteName(StringBuilder sb);
        StringBuilder WriteConstraint(StringBuilder sb);
    }
    public interface IGenericArgument
    {
        StringBuilder Write(StringBuilder sb);
    }

    public record GenericConstParameter(string Name, BType Type) : IGenericParameter, IValue
    {
        StringBuilder IGenericParameter.WriteName(StringBuilder sb) => sb.Write(Name);
        StringBuilder IGenericParameter.WriteConstraint(StringBuilder sb) => sb.Write(" where ").Write(Name).Write(" : const ").Write(Type);
        StringBuilder IGenericArgument.Write(StringBuilder sb) => sb.Write("const ").Write(Name);
        StringBuilder IValue.Write(StringBuilder sb) => sb.Write(Name);
    }
    public record GenericTypeParameter(string Name) : IGenericParameter
    {
        StringBuilder IGenericParameter.WriteName(StringBuilder sb) => sb.Write(Name);
        StringBuilder IGenericParameter.WriteConstraint(StringBuilder sb) => sb;
        StringBuilder IGenericArgument.Write(StringBuilder sb) => sb.Write(Name);
    }
}
