using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeefConstruct
{
    public interface IName
    {
        string Name { get; }
        StringBuilder Write(StringBuilder sb) => sb.Append(Name);
    }

    public interface IDefinition
    {
        StringBuilder Write(StringBuilder sb);
    }
    public interface IContext
    {
        StringBuilder Write(StringBuilder sb);
    }
}
