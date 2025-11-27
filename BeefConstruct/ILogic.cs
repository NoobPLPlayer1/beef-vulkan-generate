using System.Collections;
using System.Text;

namespace BeefConstruct
{
    public interface ILogic
    {
        StringBuilder Write(StringBuilder sb);
    }

    public record OperatorSeries(string Operator, params IValue[] Values) : IValue
    {
        StringBuilder IValue.Write(StringBuilder sb)
        {
            bool first = true;
            foreach(var value in Values)
            {
                if (!first)
                {
                    sb.Write($" {Operator} (.)");
                }
                sb.Write(value);
                first = false;
            }
            return sb;
        }

        BType IValue.Type => Values[0].Type;
    }

    abstract public record FunctionCall : IValue, ILogic, IEnumerable<IValue>, IEnumerable<IGenericArgument>
    {
        public IGenericArgument[] GenericArgument { get; }
        public IValue[] Arguments { get; }
        //public BType Type => Function.Type;
        int argumentIndex;
        int genericIndex;

        public FunctionCall(IFunction function)
        {
            Arguments = new IValue[function.Parameters.Count];
            GenericArgument = new IGenericArgument[function.GenericArguments.Count];
        }

        StringBuilder ILogic.Write(StringBuilder sb) => sb.Indent().Write((IValue)this).EndLine();

        public abstract StringBuilder Write(StringBuilder sb);

        public IValue[] StartArguments
        {
            init
            {
                foreach (var item in value)
                    PassArgument(item);
            }
        }
        public IGenericArgument[] StartGenerics
        {
            init
            {
                foreach (var item in value)
                    PassGeneric(item);
            }
        }


        public void PassArgumentRange(IEnumerable<IParameter> arguments)
        {
            foreach (var argument in arguments)
                PassArgument((IValue)argument);
        }
        public void PassArgumentRange(params IValue[] arguments)
        {
            foreach (var argument in arguments)
                PassArgument(argument);
        }
        public void PassArgument(IValue argument)
        {
            if (argumentIndex < Arguments.Length)
            {
                Arguments[argumentIndex++] = argument;
            }
            else
                Console.WriteLine($"To many arguments in call! {argumentIndex} / {Arguments.Length}");
        }
        public void PassGenericRange(params IGenericArgument[] arguments)
        {
            foreach (var argument in arguments)
                PassGeneric(argument);
        }
        public void PassGenericRange(IEnumerable<IGenericArgument> arguments)
        {
            foreach (var argument in arguments)
                PassGeneric(argument);
        }
        public void PassGeneric(IGenericArgument argument)
        {
            if (genericIndex < Arguments.Length)
            {
                GenericArgument[genericIndex++] = argument;
            }
            else
                Console.WriteLine($"To many generic arguments in call! {genericIndex} / {Arguments.Length}");
        }

        public void Add(IValue argument) => PassArgument(argument);
        public void Add(IValue[] argument) => PassArgumentRange(argument);
        public void Add(IGenericArgument argument) => PassGeneric(argument);
        public void Add(IGenericArgument[] argument) => PassGenericRange(argument);
        public IEnumerator<IValue> GetEnumerator() => ((IEnumerable<IValue>)Arguments).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => Arguments.GetEnumerator();
        IEnumerator<IGenericArgument> IEnumerable<IGenericArgument>.GetEnumerator() => ((IEnumerable<IGenericArgument>)GenericArgument).GetEnumerator();

        public abstract BType Type { get; }
    }

    public record MemberFunctionCall(IValue Object, MemberFunction Function) : FunctionCall(Function)
    {
        public override StringBuilder Write(StringBuilder sb)
        {
            sb.Write(Object).Dot().Write(Function.Name).Write(GenericArgument);
            IEnumerator<IValue> enumerator = sb.OverArguments(Arguments).GetEnumerator();
            for (int k = 0; enumerator.MoveNext(); k++)
            {
                if (Function.Parameters[k] is RefArgument refArg)
                {
                    if (refArg.RefrenceValue == RefType.Out || refArg.RefrenceValue == RefType.Ref)
                        sb.Write(refArg.RefrenceValue).Next().Write(enumerator.Current);
                    else
                        sb.Write(enumerator.Current);
                }
                else
                    sb.Write(enumerator.Current);
            }
            //foreach (IValue value in sb.OverArguments(Arguments))
            //    sb.Write(value);
            return sb;
        }

        public override BType Type => Function.Type;
    }

    public record StaticFunctionCall : FunctionCall
    {
        public IContext Context { get; }
        public IFunction Function { get; }
        public StaticFunctionCall(IContext Context, IFunction Function) : base(Function)
        {
            this.Function = Function;
            this.Context = Context;
        }

        public override StringBuilder Write(StringBuilder sb)
        {
            sb.Write(Context).Dot().Write(Function.Name).Write(GenericArgument);
            IEnumerator<IValue> enumerator = sb.OverArguments(Arguments).GetEnumerator();
            for (int k = 0; enumerator.MoveNext(); k++)
            {
                if (Function.Parameters[k] is RefArgument refArg)
                {
                    if (refArg.RefrenceValue == RefType.Out || refArg.RefrenceValue == RefType.Ref)
                        sb.Write(refArg.RefrenceValue).Write(enumerator.Current);
                    else
                        sb.Write(enumerator.Current);
                }
                else
                    sb.Write(enumerator.Current);
            }
            return sb;
        }

        public override BType Type => Function.ReturnType;
    }

    public record FunctionPointerCall(IValue Value, IFunction Definition) : FunctionCall(Definition)
    {
        public override StringBuilder Write(StringBuilder sb)
        {
            sb.Write(Value).Write(GenericArgument);
            IEnumerator<IValue> enumerator = sb.OverArguments(Arguments).GetEnumerator();
            for (int k = 0; enumerator.MoveNext(); k++)
            {
                if (Definition.Parameters[k] is RefArgument refArg)
                {
                    if (refArg.RefrenceValue == RefType.Out || refArg.RefrenceValue == RefType.Ref)
                        sb.Write(refArg.RefrenceValue).Write(enumerator.Current);
                    else
                        sb.Write(enumerator.Current);
                }
                else
                    sb.Write(enumerator.Current);
            }
            return sb;
        }

        public override BType Type => Definition.ReturnType;
    }
}
