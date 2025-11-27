using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeefConstruct
{

    public record CaseEnumGroup(string Name, BType Type, IContext Context) : Attributable, IDefinition, IContext
    {
        public List<CaseEnum> Fields = new();

        public CaseEnumGroup AddField(string name, IValue value, out CaseEnum field)
        {
            Fields.Add(field = new(this, name, value));
            return this;
        }

        public BType GetBeefType() => new(Name, Context);
        StringBuilder IContext.Write(StringBuilder sb) => sb.Write(Context).Dot().Write(Name);
        public StringBuilder Write(StringBuilder sb) => sb.Write(Attributes).Indent().Write("enum").Next().Write(Name).Write(" : ").Write(Type).Open().Write(Fields).Close();
    }

    public record CaseEnum(CaseEnumGroup EnumGroup, string Name, IValue Value) : IValue
    {
        public BType Type => EnumGroup.Type;

        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write("case ").Write(Name).Write(" = ").Write(Value).EndLine();
        StringBuilder IValue.Write(StringBuilder sb) => sb.Write(EnumGroup.Name).Dot().Write(Name);
    }
}
