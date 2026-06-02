using System.Collections;
using System.Text;

namespace BeefConstruct
{
    public interface IAttibute
    {
        StringBuilder Write(StringBuilder sb);
    }
    public record Attrib(string Name) : IAttibute, IEnumerable<string>
    {
        public static IAttibute LinkName(string linkName) => new Attrib("LinkName") { $"\"{linkName}\"" };
        public static IAttibute CallingConvention = new Attrib("CallingConvention") { ".Stdcall" };
        public static IAttibute AllowDuplicates = new Attrib("AllowDuplicates");
        public static IAttibute Commutable = new Attrib("Commutable");
        public static IAttibute Union = new Attrib("Union");
        public static IAttibute CRepr = new Attrib("CRepr");
        public static IAttibute IgnoreErrors = new Attrib("IgnoreErrors");
        public static IAttibute NoShow = new Attrib("NoShow");
        public static IAttibute Inline = new Attrib("Inline");

        public List<string> Values = new();

        public void Add(string value)
        {
            Values.Add(value);
        }
        public void AddValue(string name, string value)
        {
            Values.Add($"{name} = {value}");
        }


        public StringBuilder Write(StringBuilder sb)
        {
            foreach (var item in sb.Write(Name).OverArguments(Values))
            {
                sb.Write(item);
            }
            return sb;
        }

        public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)Values).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)Values).GetEnumerator();
    }
}
