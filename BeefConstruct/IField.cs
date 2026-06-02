using System.Collections;
using System.Text;

namespace BeefConstruct
{
    public interface IField
    {
        string Name { get; }
        BType Type { get; }
        StringBuilder Write(StringBuilder sb);
    }

    abstract public record Attributable : IEnumerable<IAttibute>
    {
        public List<IAttibute> Attributes { get; init; } = new();

        public Attributable()
        {
        }
        public Attributable(Attributable attributable)
        {
            Attributes = new(attributable.Attributes);
        }

        public void Add(IAttibute argument) => Attributes.Add(argument);

        public IEnumerator<IAttibute> GetEnumerator() => ((IEnumerable<IAttibute>)Attributes).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)Attributes).GetEnumerator();

        protected StringBuilder WriteAttributes(StringBuilder sb)
        {
            if (Attributes.Count > 0)
                sb.Indent().Write(Attributes).NextLine();
            return sb;
        }
    }

    public interface IFunction
    {
        public string Name { get; set; }
        public BType ReturnType { get; }
        public List<IParameter> Parameters { get; }
        public List<IGenericParameter> GenericArguments { get; }
    }

    abstract public record Function : Attributable, IEnumerable<IGenericParameter>, IField, IFunction
    {
        public string Name { get; set; }
        public BType ReturnType { get; set; }
        public Access Access { get; set; } = Access.Public;
        public List<IParameter> Parameters { get; init; } = new();
        public List<IGenericParameter> GenericArguments { get; init; } = new();

        public Function(string name, BType returnType)
        {
            Name = name;
            ReturnType = returnType;
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)GenericArguments).GetEnumerator();
        IEnumerator<IGenericParameter> IEnumerable<IGenericParameter>.GetEnumerator() => ((IEnumerable<IGenericParameter>)GenericArguments).GetEnumerator();
        public abstract StringBuilder Write(StringBuilder sb);

        public BType Type => ReturnType;
    }
    public record ExternalFunction : Function
    {


        public ExternalFunction(string name, BType returnType, string linkName) : base(name, returnType)
        {
            Attributes.Add(Attrib.LinkName(linkName));
            Attributes.Add(Attrib.CallingConvention);
        }

        public override StringBuilder Write(StringBuilder sb)
        {
            foreach (IParameter argument in WriteAttributes(sb).Indent().Write(Access).Write("static extern").Next().Write(ReturnType).Next().Write(Name).Write(GenericArguments).OverArguments(Parameters))
                argument.Write(sb);

            return sb.WriteConstraints(GenericArguments).EndLine();
        }
    }

    public record StaticFunction : Function
    {
        public StaticFunction(string name, BType returnType) : base(name, returnType)
        {
        }
        public override StringBuilder Write(StringBuilder sb)
        {
            foreach (IParameter argument in WriteAttributes(sb).Indent().Write(Access).Write("static").Next().Write(ReturnType).Next().Write(Name).Write(GenericArguments).OverArguments(Parameters))
                argument.Write(sb);

            return sb.WriteConstraints(GenericArguments).Write(CodeScope);
        }

        public IScope CodeScope { get; set; } = new Scope();
    }
    public record MemberFunction : Function
    {
        public bool IsMutable;
        public MemberFunction(string name, BType returnType) : base(name, returnType)
        {
        }

        public override StringBuilder Write(StringBuilder sb)
        {
            foreach (IParameter argument in WriteAttributes(sb).Indent().Write(Access).Write(ReturnType).Next().Write(Name).Write(GenericArguments).OverArguments(Parameters))
                argument.Write(sb);

            if (IsMutable)
                sb.Next().Write("mut");

            return sb.WriteConstraints(GenericArguments).Write(CodeScope);
        }

        public IScope CodeScope { get; set; } = new Scope();
    }

    public enum Access
    {
        Default,
        Public,
        Internal,
        Protected,
        Private,
    }

    public record Property(string Name, BType Type) : Attributable, IField, IValue
    {
        public Access Access { get; set; } = Access.Public;
        public bool IsStatic { get; set; } = false;
        public IScope Get { get; set; }
        public IScope Set { get; set; }
        public bool GetMut = false;
        public bool SetMut = true;

        public StringBuilder Write(StringBuilder sb) => sb.Write(Name);

        StringBuilder IField.Write(StringBuilder sb)
        {
            WriteAttributes(sb).Indent().Write(Access).Write(IsStatic ? "static " : "").Write(Type).Next().Write(Name).Open();
            if (Get is not null)
                sb.Indent().Write("[System.Inline] get ").Write(GetMut ? " mut" : "").Write(Get);
            if (Set is not null)
                sb.Indent().Write("[System.Inline] set ").Write(SetMut ? " mut" : "").Write(Set);
            return sb.Close();
        }
    }
    //public record FunctionPointerField(string Name, FunctionDefinition Definition) : Attributable, IField, IValue
    //{
    //    public Access Access { get; init; } = Access.Public;
    //    public bool IsStatic { get; set; } = false;
    //    StringBuilder IValue.Write(StringBuilder sb) => sb.Write(Name);
    //    StringBuilder IField.Write(StringBuilder sb) => sb.Write(Attributes).Indent().Write(Access).Write(IsStatic ? "static " : "").Write(Type).Next().Write(Name);

    //    public BType Type => Definition.GetBeefType();
    //}

    public record Field(string Name, BType Type) : Attributable, IField, IValue
    {
        public Access Access { get; init; } = Access.Public;
        public bool IsStatic { get; set; } = false;
        public ILogic Destructor { get; set; }
        public IValue InitialValue { get; set; }

        public StringBuilder Write(StringBuilder sb) => sb.Write(Name);

        StringBuilder IField.Write(StringBuilder sb)
        {
            WriteAttributes(sb).Indent().Write(Access).Write(IsStatic ? "static " : "").Write(Type).Next().Write(Name);
            if (InitialValue is not null)
                sb.Write(" = ").Write(InitialValue);
            if (Destructor is not null)
                sb.Write(" ~ ").Write(Destructor);
            return sb.EndLine();
        }
    }
    public record ConstField(string Name, ConstValue Value) : Attributable, IField, IValue
    {
        public Access Access { get; init; } = Access.Public;

        public BType Type => Value.Type;

        public StringBuilder Write(StringBuilder sb) => sb.Write(Name);

        StringBuilder IField.Write(StringBuilder sb) => sb.Write(Attributes).Indent().Write(Access).Write("const ").Write(Type).Next().Write(Name).Write(" = ").Write(Value).EndLine();
    }
}
