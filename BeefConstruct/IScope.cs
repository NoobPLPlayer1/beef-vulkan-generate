using System.Text;

namespace BeefConstruct
{
    public interface IScope
    {
        StringBuilder Write(StringBuilder sb);
        void AddLogic(ILogic logic);
    }

    public record ImmediateReturn(IValue Value) : IScope
    {
        public void AddLogic(ILogic logic)
        {
            throw new NotImplementedException();
        }

        public StringBuilder Write(StringBuilder sb) => sb.Write(" => ").Write(Value).TrimEnd('\n').TrimEnd('\r').EndLine();
    }

    public record Scope : Attributable, ILogic, IScope
    {
        public string Prescope = string.Empty;
        public List<ILogic> Lines = new();

        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write(Prescope).Write(Attributes).Indent().Open().Write(Lines).Close();

        public Scope Declare(string name, BType type, out Variable Variable)
        {
            Lines.Add(Variable = new(name, type));
            return this;
        }

        public Scope Add(ILogic logic)
        {
            Lines.Add(logic);
            return this;
        }

        void IScope.AddLogic(ILogic logic)
        {
            Add(logic);
        }

        public static Scope Create(Action<Scope> initialize)
        {
            Scope scope = new();
            initialize(scope);
            return scope;
        }
    }
}
