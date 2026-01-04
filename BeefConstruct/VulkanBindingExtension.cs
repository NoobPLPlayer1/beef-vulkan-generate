using BeefConstruct;
using System.Text;

public static class VulkanBindingExtension
{
    public static Dictionary<string, string> NamespaceMapping = new();
    public static Dictionary<string, string> PrimitiveTypeMapping = new();
    public static Dictionary<string, string> TranslateWords = new();
    static int TabCount;
    public static StringBuilder Indent(this StringBuilder sb) => sb.Append('\t', TabCount);
    public static StringBuilder Open(this StringBuilder sb) => sb.TrimEnd('\n').TrimEnd('\r').AppendLine().Append('\t', TabCount++).AppendLine("{");
    public static StringBuilder Close(this StringBuilder sb) => sb.TrimEnd('\n').TrimEnd('\r').AppendLine().Append('\t', --TabCount).AppendLine("}");

    public static IEnumerable<T> OverAttributes<T>(this StringBuilder sb, IEnumerable<T> enumerable)
    {
        sb.Begin('[');
        foreach (var t in enumerable)
        {
            yield return t;
            sb.NextItem();
        }
        sb.End(']');
    }
    public static IEnumerable<T> OverArguments<T>(this StringBuilder sb, IEnumerable<T> enumerable)
    {
        sb.Begin();
        bool didSomehing = false;
        foreach (var t in enumerable)
        {
            yield return t;
            sb.NextItem();
            didSomehing = true;
        }
        if (!didSomehing)
            sb.NextItem();
        sb.End();
    }
    public static IEnumerable<T> OverGenericArguments<T>(this StringBuilder sb, IEnumerable<T> enumerable)
    {
        sb.Begin('<');
        bool didSomehing = false;
        foreach (var t in enumerable)
        {
            yield return t;
            sb.NextItem();
            didSomehing = true;
        }
        if (!didSomehing)
            sb.NextItem();
        sb.End('>');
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
    public static IEnumerable<T> Over<T>(this StringBuilder sb, IEnumerable<T> enumerable)
    {
        sb.AppendLine();
        foreach (var t in enumerable)
        {
            yield return t;
        }
        sb.AppendLine();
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

    public static StringBuilder TrimEnd(this StringBuilder sb, char c = '\n')
    {
        while (sb[sb.Length - 1] == c)
            sb.Remove(sb.Length - 1, 1);
        return sb;
    }
    public static StringBuilder Begin(this StringBuilder sb, char c = '(') => sb.Append(c);
    public static StringBuilder End(this StringBuilder sb, char c = ')') => sb.TrimEnd('\n').TrimEnd('\r').Remove(sb.Length - 2, 2).Append(c);
    public static StringBuilder NextItem(this StringBuilder sb) => sb.Append(", ");
    public static StringBuilder NextLine(this StringBuilder sb) => sb.TrimEnd('\n').TrimEnd('\r').Append("\n");
    public static StringBuilder EndLine(this StringBuilder sb) => sb.TrimEnd('\n').TrimEnd('\r').Append(";\n");
    public static StringBuilder Done(this StringBuilder sb) => sb.TrimEnd('\n').TrimEnd('\r').Append(";");
    public static StringBuilder Next(this StringBuilder sb) => sb.Append(' ');
    public static StringBuilder Dot(this StringBuilder sb) => sb.Append('.');
    public static StringBuilder Into(this StringBuilder sb) => sb.Append("=> ");
    public static StringBuilder Comment(this StringBuilder sb, string comment) => sb.Append("///").Append(comment);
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

                AppendWord(generatedWord);
            }
            word.Append(c);
        }
        string lastWord = word.ToString();
        word.Clear();

        AppendWord(lastWord);
        return sb;

        void AppendWord(string word)
        {
            if (TranslateWords.TryGetValue(word, out var otherWord))
                sb.Append(otherWord);
            else
                sb.Append(word);
        }
    }


    public static StringBuilder WriteFieldName(this StringBuilder sb, ReadOnlySpan<char> str)
    {
        if (str.Length > 1)
        {
            sb.Append(char.ToUpper(str[0]));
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

                AppendWord(generatedWord);
                nextUpper = true;
            }
            else
            {
                word.Append(nextUpper ? char.ToUpper(c) : char.ToLower(c));
                nextUpper = false;
            }
        }
        string lastWord = word.ToString();
        AppendWord(lastWord);
        return sb;

        void AppendWord(string word)
        {
            if (TranslateWords.TryGetValue(word, out var otherWord))
                sb.Append(otherWord);
            else
                sb.Append(word);
        }
    }
}