using BeefConstruct;
using System.Text;
using VulkanType = BeefConstruct.Type;

static class VulkanBindingExtension
{
    public static Dictionary<string, string> NamespaceMapping = new();
    public static Dictionary<string, string> PrimitiveTypeMapping = new();
    public static HashSet<string> BannedWords = new();
    static int TabCount;
    public static StringBuilder Indent(this StringBuilder sb) => sb.Append('\t', TabCount);
    public static StringBuilder Open(this StringBuilder sb) => sb.AppendLine().Append('\t', TabCount++).AppendLine("{");
    public static StringBuilder Close(this StringBuilder sb) => sb.AppendLine().Append('\t', --TabCount).AppendLine("}");

    public static IEnumerable<T> OverArguments<T>(this StringBuilder sb, IEnumerable<T> enumerable)
    {
        sb.Begin();
        foreach (var t in enumerable)
        {
            yield return t;
            sb.NextItem();
        }
        sb.End();
    }
    public static IEnumerable<T> OverScope<T>(this StringBuilder sb, IEnumerable<T> enumerable)
    {
        sb.Open();
        foreach (var t in enumerable)
        {
            sb.NextLine().Indent();
            yield return t;
        }
        sb.Close();
    }
    public static IEnumerable<T> OverScope<T>(this StringBuilder sb, IEnumerable<T> enumerable, string scopeName)
    {
        sb.Append(scopeName).Next().Open();
        foreach (var t in enumerable)
        {
            sb.NextLine().Indent();
            yield return t;
        }
        sb.Close();
    }
    public static IEnumerable<T> OverLines<T>(this StringBuilder sb, IEnumerable<T> enumerable)
    {
        foreach (var t in enumerable)
        {
            sb.AppendLine().Indent();
            yield return t;
        }
        sb.AppendLine();
    }
    public static IEnumerable<T> OverExtension<T>(this StringBuilder sb, IEnumerable<T> enumerable, VulkanType extension)
    {
        sb.Write("extension").Next().Write(extension._Name).Next().Open();
        foreach (var t in enumerable)
        {
            sb.NextLine().Indent();
            yield return t;
        }
        sb.Close();
    }
    public static IEnumerable<T> OverNamespace<T>(this StringBuilder sb, IEnumerable<T> enumerable, string @namespace)
    {
        sb.Write("namespace").Next().Write(@namespace).Next().Open();
        foreach (var t in enumerable)
        {
            sb.NextLine().Indent();
            yield return t;
        }
        sb.Close();
    }

    public static StringBuilder Begin(this StringBuilder sb) => sb.Append('(');
    public static StringBuilder End(this StringBuilder sb) => sb.Remove(sb.Length - 2, 2).Append(')');
    public static StringBuilder NextItem(this StringBuilder sb) => sb.Append(", ");
    public static StringBuilder NextLine(this StringBuilder sb) => sb.Append("\n");
    public static StringBuilder EndLine(this StringBuilder sb) => sb.Append(";\n");
    public static StringBuilder Done(this StringBuilder sb) => sb.Append(";");
    public static StringBuilder Next(this StringBuilder sb) => sb.Append(' ');
    public static StringBuilder Dot(this StringBuilder sb) => sb.Append('.');
    public static StringBuilder Into(this StringBuilder sb) => sb.Append("=> ");
    public static StringBuilder OpenExtension(this StringBuilder sb, Tag tag) => sb.Append(tag.Name).Next().Open();
    public static StringBuilder CloseExtension(this StringBuilder sb) => sb.Close();
    public static StringBuilder Comment(this StringBuilder sb, string comment) => sb.Append("///").Append(comment);

    public static StringBuilder WriteLinkAttribute(this StringBuilder sb, Command command) => sb.Append("[LinkName(\"").Append(command.Proto.Name).Append("\"), CallingConvention(.Stdcall)]");
    public static StringBuilder WriteCommandCall(this StringBuilder sb, Command command)
    {
        sb.WriteVkLowerAsBeef(command.Proto.Name);
        foreach (var p in sb.OverArguments(command.Param))
        {
            sb.Append(p.PreCall).Append(p.Name);
        }
        return sb;
    }

    public static StringBuilder WriteCommandParams(this StringBuilder sb, Command command)
    {
        sb.WriteVkLowerAsBeef(command.Proto.Name);
        foreach (var p in sb.OverArguments(command.Param))
        {
            sb.WriteParam(p);
        }
        return sb;
    }

    public static StringBuilder WriteCommand(this StringBuilder sb, Command command, ReadOnlySpan<char> access) => sb.Append(access).Next().WriteType(command.Proto.Type).WriteRefrences(command).Next().WriteCommandParams(command);
    public static StringBuilder WriteMember(this StringBuilder sb, Member member, ReadOnlySpan<char> access) => sb.Append(access).Next().WriteType(member.Type).WriteRefrences(member).Next().WriteFieldName(member.Name);

    public static StringBuilder WriteRefrences(this StringBuilder sb, Param member) => sb.WriteRefrences(member.Text, "???PARAM_DYNAMIC_VALUE???");
    public static StringBuilder WriteRefrences(this StringBuilder sb, Command member) => sb.WriteRefrences(member.Proto.Text, "???PROTO_DYNAMIC_VALUE???");
    public static StringBuilder WriteRefrences(this StringBuilder sb, Member member) => sb.WriteRefrences(member.Text, member.Enum);
    public static StringBuilder WriteRefrences(this StringBuilder sb, List<string> pointerArray, string constValue)
    {
        var enumerator = pointerArray.GetEnumerator();
        while (enumerator.MoveNext())
        {
            int pointerDepth = enumerator.Current.Count(c => c == '*');
            if(pointerDepth > 0)
            {
                sb.Append('*', pointerDepth);
            }
            else if(enumerator.Current == "[")
            {
                if(enumerator.MoveNext() && enumerator.Current == "]")
                {
                    sb.Dot().Append(constValue);
                }
            }
            else if(enumerator.Current.Contains('[') && enumerator.Current.Contains(']'))
            {
                sb.Append(enumerator.Current);
            }
        }
        return sb;
    }
    public static StringBuilder WriteEquals(this StringBuilder sb, ReadOnlySpan<char> str) => sb.Append(" = ").Append(str);
    public static StringBuilder Write(this StringBuilder sb, ReadOnlySpan<char> str) => sb.Append(str);
    public static StringBuilder WriteParam(this StringBuilder sb, Param type) => sb.Write(type.Ref).Next().WriteType(type.Type).WriteRefrences(type).Next().WritePointerAsBeef(type);
    public static StringBuilder WriteLocal(this StringBuilder sb, Param type) => sb.WriteType(type.Type).WriteRefrences(type).Next().WritePointerAsBeef(type);
    public static StringBuilder WritePointerAsBeef(this StringBuilder sb, Param param) 
    {
        if (param.Text.Count == 0)
            return sb.Append(param.Name);
        for(int k = 0; k < param.Name.Length; k++)
        {
            if (param.Name[k] != 'p')
            {
                return sb.Append(char.ToLower(param.Name[k]) + param.Name[(k + 1)..]);
            }
        }
        throw new ArgumentException("Pointer name only contained 'p's!");
    }

    public static StringBuilder WriteType(this StringBuilder sb, string str)
    {
        if (PrimitiveTypeMapping.TryGetValue(str, out var value))
            return sb.Append(value);
        else
            return WriteVkLowerAsBeef(sb, str);
    }

    public static StringBuilder WriteVkLowerAsBeef(this StringBuilder sb, ReadOnlySpan<char> str)
    {
        StringBuilder word = new();
        foreach (var c in str)
        {
            if (char.IsUpper(c))
            {
                string generatedWord = word.ToString();
                word.Clear();

                if (IsValidWord(generatedWord))
                    sb.Append(generatedWord);
            }
            word.Append(c);
        }
        string lastWord = word.ToString();
        word.Clear();

        if (IsValidWord(lastWord))
            return sb.Append(lastWord);
        return sb;

        static bool IsValidWord(string word) => !BannedWords.Contains(word) && word.Length > 1;
    }


    public static StringBuilder WriteFieldName(this StringBuilder sb, ReadOnlySpan<char> str)
    {
        if (str.Length > 1)
        {
            if (char.IsLower(str[1]))
                sb.Append(char.ToUpper(str[0]));
            else if(str[0] == 'p')
                sb.Append(str[0]);
            return sb.Append(str[1..]);
        }
        else
            return sb.Append(char.ToUpper(str[0]));
    }

    public static StringBuilder WriteVkUpperAsBeef(this StringBuilder sb, ReadOnlySpan<char> str)
    {
        bool nextUpper = true;
        StringBuilder word = new();
        foreach (var c in str)
        {
            if(c == '_')
            {
                string generatedWord = word.ToString();
                word.Clear();

                if (!BannedWords.Contains(generatedWord))
                    sb.Append(generatedWord);
                nextUpper = true;
            }
            else
            {
                word.Append(nextUpper ? char.ToUpper(c) : char.ToLower(c));
                nextUpper = false;
            }
        }
        string lastWord = word.ToString();
        if (!BannedWords.Contains(lastWord))
            return sb.Append(lastWord);
        return sb;
    }
}