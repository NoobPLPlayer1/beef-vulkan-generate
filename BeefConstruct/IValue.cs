using System.Text;

namespace BeefConstruct
{
    public interface IValue
    {
        StringBuilder Write(StringBuilder sb);
        BType Type { get; }
    }

    public record Return(IValue Value) : ILogic
    {
        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write("return").Next().Write(Value).EndLine();
    }
    public record MixinReturn(IValue Value) : ILogic
    {
        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write(Value).NextLine();
    }

    public record ConstValue(string Value, BType Type) : IValue, IGenericArgument
    {
        public StringBuilder Write(StringBuilder sb) => sb.Write(Value);

        public static ConstValue Uninitialized(BType type) => new("?", type);
        public static ConstValue Zero(BType type) => new("default", type);
    }
}
