using System.Text;

namespace BeefConstruct
{
    public interface IDeclaration
    {
        StringBuilder Write(StringBuilder sb);
        BType Type { get; }
    }

    public record Variable(string Name, BType Type) : IDeclaration, IValue, ILogic, IParameter
    {

        public Variable AccessIndex(IValue value)
        {
            StringBuilder sb = new();
            sb.Write(Name).Append('[').Write(value).Append(']');
            return new(sb.ToString(), Type.Underlying);
        }
        public Variable AccessField(string fieldName, BType fieldType)
        {
            StringBuilder sb = new();
            sb.Write(Name).Dot().Write(fieldName);
            return new(sb.ToString(), fieldType);
        }

        public Variable Derefrence()
        {
            return new($"(*{Name})", Type.Underlying);
        }

        public Variable Refrence()
        {
            return new($"(&{Name})", Type.Ptr());
        }
        StringBuilder IValue.Write(StringBuilder sb) => sb.Write(Name);
        StringBuilder IDeclaration.Write(StringBuilder sb) => sb.Write(Type).Next().Write(Name);
        StringBuilder ILogic.Write(StringBuilder sb) => sb.Indent().Write(Type).Next().Write(Name).EndLine();
        StringBuilder IParameter.Write(StringBuilder sb) => sb.Write((IDeclaration)this);
    }

    public interface IParameter
    {
        string Name { get; }
        BType Type { get; }
        StringBuilder Write(StringBuilder sb);
    }

    public record OptionalArgument : Variable, IParameter
    {
        public OptionalArgument(string Name, BType Type, IValue DefaultArgument) : base(Name, Type)
        {
            this.DefaultArgument = DefaultArgument;
        }

        public IValue DefaultArgument { get; set; }

        StringBuilder IParameter.Write(StringBuilder sb) => sb.Write((IDeclaration)this).Write(" = ").Write(DefaultArgument);
    }
    public record RefArgument : Variable, IValue, IParameter
    {
        public RefArgument(string Name, BType Type, RefType RefrenceValue) : base(Name, Type)
        {
            this.RefrenceValue = RefrenceValue;
        }

        public RefType RefrenceValue { get; set; } = RefType.None;

        StringBuilder IValue.Write(StringBuilder sb) => sb.Write(RefrenceValue == RefType.Ref ? RefType.Ref : RefType.None).Write(Name);
        //StringBuilder IValue.Write(StringBuilder sb) => sb.Write(RefrenceValue == RefType.In ? RefType.None : RefrenceValue).Write((IDeclaration)this);
        StringBuilder IParameter.Write(StringBuilder sb) => sb.Write(RefrenceValue).Write((IDeclaration)this);
    }
}
