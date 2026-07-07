using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeefConstruct
{

    public record BFile(string FileName) : IDefinition, IContext
    {
        public List<string> PreprocessorCommands = new();
        public List<string> Usings = new();
        public List<IContext> Namespaces = new();

        public BFile AddNamespace(string name, out Namespace beefNamespace)
        {
            Namespaces.Add(beefNamespace = new(name, this));
            return this;
        }
        public BFile AddDataType(string name, out DataDefinition beefNamespace)
        {
            Namespaces.Add(beefNamespace = new(name, this));
            return this;
        }

        public BFile AddUsing(string use)
        {
            Usings.Add(use);
            return this;
        }
        public BFile AddPreprocessorCommand(string use)
        {
            PreprocessorCommands.Add(use);
            return this;
        }

        public StringBuilder Write(StringBuilder sb)
        {
            foreach (var command in PreprocessorCommands)
                sb.Write(command).NextLine();
            foreach (var use in Usings)
                sb.Write("using ").Write(use).EndLine();
            foreach (var n in sb.OverLines(Namespaces))
                sb.Write((IDefinition)n);
            return sb;
        }
    }
    public record Namespace(string Name, BFile File) : IDefinition, IContext
    {
        public List<IDefinition> Definitions = new();

        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write("namespace").Next().Write(Name).Open().Write(Definitions).Close();
        StringBuilder IContext.Write(StringBuilder sb) => sb.Write(Name);
    }

    public record StaticBlock(IContext Context) : IDefinition, IEnumerable<IField>
    {
        public List<IField> Lines = new();
        public StringBuilder Write(StringBuilder sb) => sb.Indent().Write("static").Open().Write(Lines).Close();
        IEnumerator<IField> IEnumerable<IField>.GetEnumerator() => ((IEnumerable<IField>)Lines).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)Lines).GetEnumerator();
    }

    public record DataDefinition : Attributable, IEnumerable<IDefinition>, IEnumerable<IField>, IDefinition, IContext
    {
        public string Name { get; }
        public IContext Context { get; }
        public BType? BaseType { get; set; } = null;
        public Access Access { get; set; } = Access.Default;
        public DataType Type { get; set; } = DataType.Struct;
        public bool IsStatic { get; set; } = false;

        public List<IField> Fields = new();
        public List<IDefinition> Definitions = new();

        public DataDefinition(string name, IContext context)
        {
            Name = name;
            Context = context;
        }

        public BType GetBeefType() => new(Name, Context);

        public StringBuilder Write(StringBuilder sb) => WriteAttributes(sb).Indent().Write(Access).Write(IsStatic ? "static " : "").Write(Type).Next().Write(Name).Write(BaseType is null ? "" : $" : {BaseType}").Open().Write(Fields).Write(Definitions).Close();
        StringBuilder IContext.Write(StringBuilder sb) => sb.Write(Context).Dot().Write(Name);
        public override string ToString()
        {
            StringBuilder sb = new();
            Write(sb);
            return sb.ToString();
        }

        IEnumerator<IField> IEnumerable<IField>.GetEnumerator() => Fields.GetEnumerator();
        IEnumerator<IDefinition> IEnumerable<IDefinition>.GetEnumerator() => Definitions.GetEnumerator();
    }

    public record FunctionDefinition : Attributable, IDefinition, IContext, IFunction
    {
        public string Name { get; set; }
        public IContext Context { get; }
        public Access Access { get; set; } = Access.Default;
        public List<IGenericParameter> GenericArguments { get; init; } = new();
        public List<IParameter> Parameters { get; init; } = new();
        public BType ReturnType { get; init; } = PrimitiveBeefType.Void;

        public FunctionDefinition(string name, IContext context) : base()
        {
            Name = name;
            Context = context;
        }

        public StringBuilder Write(StringBuilder sb)
        {
            sb.Indent().Write("function").Next().Write(ReturnType).Next().Write(Name);

            if(GenericArguments.Count > 0)
                foreach (IGenericArgument argument in sb.OverGenericArguments(GenericArguments))
                    argument.Write(sb);
            foreach (IParameter argument in sb.OverArguments(Parameters))
                argument.Write(sb);

            return sb.WriteConstraints(GenericArguments).EndLine();
        }
        StringBuilder IContext.Write(StringBuilder sb) => sb.Write(Context).Dot().Write(Name);
        public BType GetBeefType() => new(Name, Context);
    }

    public enum DataType
    {
        Struct,
        Class,
    }

    public record BType(string Name, IContext? Context, string PreName = "") : IGenericArgument
    {
        public BType Underlying { get; init; }
        public BType BaseType => Underlying is null ? this : Underlying;

        public BType Ptr() => new("*", Context) { Underlying = this };
        public BType Ref() => new("", Context, "ref ") { Underlying = this };
        public BType Out() => new("", Context, "out ") { Underlying = this };
        public BType ConstArray(IValue value) => new($"[{value}]", Context) { Underlying = this };
        public BType ConstArray(int count) => new($"[{count}]", Context) { Underlying = this };
        public BType ConstArray(string str) => new($"[{str}]", Context) { Underlying = this };
        public BType Array() => new("[]", Context) { Underlying = this };
        public BType Generic(params BType[] types)
        {
            StringBuilder genericArgs = new();
            foreach(var type in genericArgs.OverGenericArguments(types))
            {
                type.Write(genericArgs);
            }
            return new($"{genericArgs}", Context) { Underlying = this };
        }

        public StringBuilder Write(StringBuilder sb)
        {
            sb.Append(PreName);
            if (Underlying is not null)
                Underlying.Write(sb);
            else if (Context is not null)
                sb.Write(Context).Dot();

            return sb.Write(Name);
        }
        public override string ToString()
        {
            StringBuilder sb = new();
            Write(sb);
            return sb.ToString();
        }
    }

    static public class DefinitionExtension
    {
        public static StringBuilder WriteConstraints(this StringBuilder sb, IEnumerable<IGenericParameter> args)
        {
            foreach (var arg in args)
                arg.WriteConstraint(sb);
            return sb;
        }
        public static StringBuilder Write(this StringBuilder sb, IEnumerable<IGenericParameter> args)
        {
            if (args.Any())
                foreach (var arg in sb.OverGenericArguments(args))
                    arg.WriteName(sb);
            return sb;
        }
        public static StringBuilder Write(this StringBuilder sb, IEnumerable<IGenericArgument> args)
        {
            if (args.Any())
                foreach (var arg in sb.OverGenericArguments(args))
                    arg.Write(sb);
            return sb;
        }
        public static StringBuilder Write(this StringBuilder sb, IEnumerable<IAttibute> attribs)
        {
            if (attribs.Any())
                foreach (var attrib in sb.OverAttributes(attribs))
                    attrib.Write(sb);
            return sb;
        }
        public static StringBuilder Write(this StringBuilder sb, IEnumerable<CaseEnum> definitions)
        {
            foreach (var block in definitions)
                block.Write(sb);
            return sb;
        }
        public static StringBuilder Write(this StringBuilder sb, IEnumerable<IDefinition> definitions)
        {
            foreach (var block in definitions)
                block.Write(sb);
            return sb;
        }
        public static StringBuilder Write(this StringBuilder sb, IEnumerable<IField> lines)
        {
            foreach (var block in lines)
                block.Write(sb);
            return sb;
        }
        public static StringBuilder Write(this StringBuilder sb, IEnumerable<ILogic> lines)
        {
            foreach (var block in lines)
                block.Write(sb);
            return sb;
        }

        public static StringBuilder Write(this StringBuilder sb, IDefinition def) => def.Write(sb);
        public static StringBuilder Write(this StringBuilder sb, IDeclaration def) => def.Write(sb);
        public static StringBuilder Write(this StringBuilder sb, ILogic def) => def.Write(sb);
        public static StringBuilder Write(this StringBuilder sb, IField def) => def.Write(sb);
        public static StringBuilder Write(this StringBuilder sb, IValue def) => def.Write(sb);
        public static StringBuilder Write(this StringBuilder sb, IContext def) => def.Write(sb);
        public static StringBuilder Write(this StringBuilder sb, IScope def) => def.Write(sb);
        public static StringBuilder Write(this StringBuilder sb, BType def) => def.Write(sb);
        public static StringBuilder Write(this StringBuilder sb, RefType e) => sb.Append(e switch
        {
            RefType.In => "in ",
            RefType.Out => "out ",
            RefType.Ref => "ref ",
            _ => "",
        });
        public static StringBuilder Write(this StringBuilder sb, Access e) => sb.Append(e switch
        {
            Access.Public => "public ",
            Access.Private => "private ",
            Access.Internal => "internal ",
            Access.Protected => "protected ",
            _ => "",
        });
        public static StringBuilder Write(this StringBuilder sb, DataType e) => sb.Append(e switch
        {
            DataType.Struct => "struct",
            DataType.Class => "class",
            _ => "",
        });

    }


    public enum RefType
    {
        None,
        Ref,
        In,
        Out,
    }
}
