using System.Text;

namespace BeefConstruct
{
    public record Calculate(string Operation, IValue LeftHandSide, IValue RightHandSide) : IValue
    {
        public StringBuilder Write(StringBuilder sb) => sb.Append('(').Write(LeftHandSide).Next().Write(Operation).Write(LeftHandSide.Type == RightHandSide.Type ? " " : " (.)").Write(RightHandSide).Append(')');

        public BType Type => LeftHandSide.Type;
    }
    public record Assign(IValue LeftHandSide, IValue RightHandSide) : ILogic
    {
        public string AssignmentOperator = "=";
        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write(LeftHandSide).Append(' ').Write(AssignmentOperator).Append(' ').Write(RightHandSide).EndLine();
    }
    public record Preprocessor(string Line) : ILogic
    {
        public StringBuilder Write(StringBuilder sb) => sb.Write(Line).NextLine();
    }
    public record CustomLogic(string Line) : ILogic
    {
        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write(Line).EndLine();
    }
    public record DeclareLocal(IDeclaration LeftHandSide, IValue RightHandSide) : ILogic
    {
        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write(LeftHandSide).Write(" = ").Write(RightHandSide).EndLine();
        public static DeclareLocal Uninitialized(IDeclaration Variable) => new(Variable, ConstValue.Uninitialized(Variable.Type));
        public static DeclareLocal Zero(IDeclaration Variable) => new(Variable, ConstValue.Zero(Variable.Type));
    }

    public record Initilizer(BType Type) : IValue
    {
        public List<InitilizerValue> Values = new();


        public virtual StringBuilder Write(StringBuilder sb)
        {
            sb.Write(Type).Write("()").Open();
            foreach (var item in Values)
                sb.Indent().Write(item.Field.Name).Write(" = ").Write(item.Value).Append(',').NextLine();
            return sb.Close();

        }
    }
    public record SingleLineInitilizer(BType Type) : Initilizer(Type)
    {


        public override StringBuilder Write(StringBuilder sb)
        {
            sb.Write(Type).Write("() {");
            foreach (var item in Values)
                sb.Write(item.Field.Name).Write(" = ").Write(item.Value).NextItem();
            return sb.Write(" }");

        }
    }

    public record InitilizerValue(IField Field, IValue Value);

    public record Allocate(string Scope, params IValue[] Values) : IValue
    {
        StringBuilder IValue.Write(StringBuilder sb) { foreach (var arg in sb.Write(Scope).Next().Dot().OverArguments(Values)) sb.Write(arg); return sb; }

        BType IValue.Type => null;
    }
    public record AllocateArray(string Scope, params IValue[] Values) : IValue
    {
        StringBuilder IValue.Write(StringBuilder sb) { foreach (var arg in sb.Write(Scope).Next().Dot().OverAttributes(Values)) sb.Write(arg); return sb; }

        BType IValue.Type => null;
    }
}
