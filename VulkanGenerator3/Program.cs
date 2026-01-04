using System.Diagnostics;
using System.Net;
using System.Xml;
using static Help;

Logger totalTimeLogger = new();
Logger logger = new();
Stream stream;


if (File.Exists("vulkan_registry.xml"))
{
    stream = File.OpenRead("vulkan_registry.xml");
    logger.Timestamp("Open read");
}
else
{
    WebRequest req = WebRequest.Create("https://raw.githubusercontent.com/KhronosGroup/Vulkan-Docs/main/xml/vk.xml");
    stream = req.GetResponse().GetResponseStream();
    logger.Timestamp("Web request");
}

XmlDocument document = new();
document.Load(stream);
stream.Dispose();
logger.Timestamp("Load data");
TranslateWords = new()
{
    ["vk"] = "",
    ["Vk"] = "",
};

List<Task> tasks = new(3);

BType beefSplitList = new("System.Collections.SplitList", null);
BType beefSpan = new("System.Span", null);

BFile beefFile = new("Vulkan");
beefFile.AddPreprocessorCommand("#pragma warning disable 4204");
beefFile.AddUsing("System");
beefFile.AddNamespace("Vulkan", out var Namespace);
DataDefinition ConstantsClass = new("Constants", Namespace)
{
    IsStatic = true,
    Type = DataType.Class,
};
DataDefinition InstanceExtensionsClass = new("InstanceExtension", Namespace)
{
    IsStatic = true,
    Type = DataType.Class,
};
DataDefinition DeviceExtensionsClass = new("DeviceExtension", Namespace)
{
    IsStatic = true,
    Type = DataType.Class,
};
StaticBlock VulkanDefinitionBlock = new(Namespace);
Namespace.Definitions.Add(ConstantsClass);
Namespace.Definitions.Add(InstanceExtensionsClass);
Namespace.Definitions.Add(DeviceExtensionsClass);
Namespace.Definitions.Add(VulkanDefinitionBlock);
Dictionary<string, BType> TypeTranslation = new(PrimitiveBeefType.Translation);
List<(XmlNode Node, DataDefinition TypeDef, BType Type)> DataTypes = new();
Dictionary<BType, DataDefinition> Handles = new();
Dictionary<string, BType> aliasType = new();
Dictionary<string, Field> extensionFunctionPointers = new();

var tags = document.SelectSingleNode("/registry/tags");
var constants = document.SelectSingleNode("/registry/enums[@name='API Constants']");
var types = document.SelectSingleNode("/registry/types");
var extensions = document.SelectNodes("/registry/extensions/extension[not(@supported='disabled')]");
var features = document.SelectNodes("/registry/feature");
var enumGroups = document.SelectNodes("/registry/enums[not(@name='API Constants')]");
var commands = document.SelectNodes("/registry/commands/command");

var structs = types.SelectNodes("./type[@category='struct']");
var emptyBitFlags = types.SelectNodes("./type[not(@requires or @alias) and @category='bitmask']");
var bitFlags = types.SelectNodes("./type[@requires and @category='bitmask']");
var bitFlagAlias = types.SelectNodes("./type[@bitvalues and @category='bitmask']");
var alias = types.SelectNodes("./type[@alias and @name]");
var handles = types.SelectNodes("./type[@category='handle' and not(@alias)]");
var unions = types.SelectNodes("./type[@category='union']");
var funcpointers = types.SelectNodes("./type[@category='funcpointer']");

var constValues = constants.SelectNodes("./enum[@value]");
var constAlias = constants.SelectNodes("./enum[@alias]");

logger.Timestamp("Prepare data");

HashSet<string> tag = new();
foreach(XmlNode t in tags)
    tag.Add(t.Attributes["name"].Value);

List<CaseEnumGroup> enumTypes = new(enumGroups.Count);

Dictionary<BType, StaticFunction> createInfoFunctions = new(); // Remove duplicates
HashSet<string> enumsAdded = new(); // Remove duplicates
HashSet<string> enumNameUsed = new(); // Remove duplicates
Attrib generatedEnum = new("VulkanGeneratedEnum");
Attrib generatedStruct = new("VulkanGeneratedStruct");
Attrib generatedFunction = new("VulkanGeneratedFunction");
DataDefinition instanceHandel = null;
DataDefinition deviceHandel = null;
foreach (XmlNode node in enumGroups)
{
    string vkEnumGroupName = node.Attributes["name"].Value;
    string beefEnumName = VkLowerToBeefTranslation(vkEnumGroupName);
    BType primitiveType = node.Attributes["bitwidth"]?.Value == "64" ? PrimitiveBeefType.UInt64 : PrimitiveBeefType.Int32;

    var enumType = new CaseEnumGroup(beefEnumName, primitiveType, Namespace)
    {
        Attributes = new()
        {
            Attrib.AllowDuplicates,
            generatedEnum,
        }
    };
    Namespace.Definitions.Add(enumType);
    var beefType = enumType.GetBeefType();

    TypeTranslation[vkEnumGroupName] = beefType;
    enumTypes.Add(enumType);

    foreach (XmlNode child in node.SelectNodes($"./enum[@value]"))
    {
        enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue(child.Attributes["value"].Value, PrimitiveBeefType.UInt32), out _);
        enumsAdded.Add(child.Attributes["name"].Value);
    }
    foreach (XmlNode child in node.SelectNodes($"./enum[@bitpos]"))
    {
        enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue($"1 << {child.Attributes["bitpos"].Value}", PrimitiveBeefType.UInt32), out _);
        enumsAdded.Add(child.Attributes["name"].Value);
    }
    foreach (XmlNode feature in features)
        foreach (XmlNode child in feature.SelectNodes($"./require/enum[@extends='{vkEnumGroupName}' and @offset]"))
        {
            if (!enumsAdded.Contains(child.Attributes["name"].Value))
            {
                int offset = int.Parse(child.Attributes["offset"].Value);
                int extNumber = int.Parse(child.Attributes["extnumber"].Value);
                int dir = child.Attributes["dir"]?.Value == "-" ? -1 : 1;
                enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue((dir * (1000000000 + (extNumber - 1) * 1000 + offset)).ToString(), PrimitiveBeefType.UInt32), out _);

                enumsAdded.Add(child.Attributes["name"].Value);
            }
        }
    foreach (XmlNode ext in extensions)
    {
        int extNumber = int.Parse(ext.Attributes["number"].Value);
        foreach (XmlNode child in ext.SelectNodes($"./require/enum[@extends='{vkEnumGroupName}' and @offset]"))
        {


            if (!enumsAdded.Contains(child.Attributes["name"].Value))
            {
                int offset = int.Parse(child.Attributes["offset"].Value);
                int dir = child.Attributes["dir"]?.Value == "-" ? -1 : 1;
                enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue((dir * (1000000000 + (extNumber - 1) * 1000 + offset)).ToString(), PrimitiveBeefType.UInt32), out _);
                enumsAdded.Add(child.Attributes["name"].Value);
            }

        }
    }
    foreach (XmlNode child in node.SelectNodes($"../feature/require/enum[@extends='{vkEnumGroupName}' and @value] | ../extensions/extension/require/enum[@extends='{vkEnumGroupName}' and @value]"))
    {
        if (!enumsAdded.Contains(child.Attributes["name"].Value))
        {
            enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue(child.Attributes["value"].Value, PrimitiveBeefType.UInt32), out _);
            enumsAdded.Add(child.Attributes["name"].Value);
        }
    }
    foreach (XmlNode child in node.SelectNodes($"../feature/require/enum[@extends='{vkEnumGroupName}' and @bitpos] | ../extensions/extension/require/enum[@extends='{vkEnumGroupName}' and @bitpos]"))
    {
        if (!enumsAdded.Contains(child.Attributes["name"].Value))
        {
            enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue($"1 << {child.Attributes["bitpos"].Value}", PrimitiveBeefType.UInt32), out _);
            enumsAdded.Add(child.Attributes["name"].Value);
        }
    }
};
logger.Timestamp("Enums done.");

foreach (XmlNode child in extensions)
{
    var extType = child.Attributes["type"].Value;

    var requireNode = child.SelectSingleNode("require");
    var versionNode = requireNode.SelectNodes("./enum")[0];
    var nameNode = requireNode.SelectNodes("./enum")[1];

    var version = int.Parse(versionNode.Attributes["value"].Value);

    var name = nameNode.Attributes["name"].Value;
    var author = name.Split('_')[1];

    var nameBegin = "VK_".Length + author.Length + "_".Length;
    var nameLength = name.Length - nameBegin - "_EXTENSION_NAME".Length;
    name = name.Substring(nameBegin, nameLength);
    name = VkUpperToBeefTranslation(name) + author.ToUpper();

    if (char.IsNumber(name[0]))
        name = "_" + name;

    var nameValue = nameNode.Attributes["value"].Value;

    var ExtensionsClass = extType == "device" ? DeviceExtensionsClass : extType == "instance" ? InstanceExtensionsClass : ConstantsClass; 

    ExtensionsClass.Fields.Add(new ConstField(name, new(nameValue, PrimitiveBeefType.String)));
    ExtensionsClass.Fields.Add(new ConstField(name + "Version", new(version.ToString(), PrimitiveBeefType.UInt32)));
}

foreach (XmlNode node in constValues)
{
    string vkName = node.Attributes["name"].Value;
    string value = node.Attributes["value"].Value;

    if (value is not null)
    {
        string vkType = node.Attributes["type"].Value;
        var type = PrimitiveBeefType.Translation[vkType];
        string beefName = VkUpperToBeefTranslation(vkName);
        ConstField field = new(beefName, new ConstValue(value.Replace("ULL", "UL"), type));
        ConstantsClass.Fields.Add(field);
        VulkanDefinitionBlock.Lines.Add(field);
        aliasType[vkName] = type;
    }
}
foreach (XmlNode node in constAlias)
{
    string vkName = node.Attributes["name"].Value;
    string vkAlias = node.Attributes["alias"].Value;
    var type = aliasType[vkAlias];
    string beefName = VkUpperToBeefTranslation(vkName);
    ConstField field = new(beefName, new ConstValue(VkUpperToBeefTranslation(vkAlias), type));
    VulkanDefinitionBlock.Lines.Add(field);
}
logger.Timestamp("Create const values");

foreach (XmlNode node in funcpointers)
    TypeTranslation[node.SelectSingleNode("name").InnerText] = PrimitiveBeefType.VoidPtr;
foreach (XmlNode node in handles)
{
    string cat = node.Attributes["category"].Value;
    string vkValue = node.SelectSingleNode("name").InnerText;
    if (vkValue is not null)
    {
        string beefValue = VkLowerToBeefTranslation(vkValue);
        DataDefinition handle = new(beefValue, Namespace);
        Namespace.Definitions.Add(handle);
        handle.BaseType = PrimitiveBeefType.UInt64;
        var beefType = handle.GetBeefType();

        TypeTranslation[vkValue] = beefType;
        Handles.Add(beefType, handle);

        var conditionalAssign = new MemberFunction("operator ??=", PrimitiveBeefType.Void) { IsMutable = true };
        Variable toSetToValue = new Variable("value", beefType);
        conditionalAssign.Parameters.Add(toSetToValue);
        conditionalAssign.CodeScope = new Scope()
        {
            new CustomLogic("if(this == 0) this = value"),
        };
        handle.Fields.Add(conditionalAssign);

        var conditionalCheck = new StaticFunction("operator bool", PrimitiveBeefType.Implicit);
        conditionalCheck.Parameters.Add(toSetToValue);
        conditionalCheck.CodeScope = new ImmediateReturn(new Calculate("!=", toSetToValue, new ConstValue("0", beefType)));
        handle.Fields.Add(conditionalCheck);

        if (handle.Name == "Instance")
            instanceHandel = handle;
        else if (handle.Name == "Device")
            deviceHandel = handle;
    }
}
foreach (XmlNode node in structs)
    CreateStruct(node);
foreach (XmlNode node in unions)
    CreateStruct(node).Attributes.Add(Attrib.Union);
foreach (XmlNode node in emptyBitFlags)
{
    var realType = TypeTranslation[node.SelectSingleNode("type").InnerText];
    TypeTranslation[node.SelectSingleNode("name").InnerText] = realType;
}
foreach (XmlNode node in bitFlags)
{
    var realType = TypeTranslation[node.Attributes["requires"].Value];
    TypeTranslation[node.SelectSingleNode("name").InnerText] = realType;
}
foreach (XmlNode node in bitFlagAlias)
{
    var realType = TypeTranslation[node.Attributes["bitvalues"].Value];
    TypeTranslation[node.SelectSingleNode("name").InnerText] = realType;
}
List<XmlNode> aliasNodes = new();
foreach (XmlNode node in alias)
{
    if (TypeTranslation.TryGetValue(node.Attributes["alias"].Value, out var realType))
    {
        TypeTranslation[node.Attributes["name"].Value] = realType;
    }
    else
        aliasNodes.Add(node);
}

while (aliasNodes.Count > 0)
{
    var leftOvers = aliasNodes.ToArray();
    aliasNodes.Clear();
    foreach (var node in leftOvers)
    {
        if (TypeTranslation.TryGetValue(node.Attributes["alias"].Value, out var realType))
            TypeTranslation[node.Attributes["name"].Value] = realType;
        else
            aliasNodes.Add(node);
    }
} 

foreach (var (node, dataType, type) in DataTypes)
    InitializeDataType(node, dataType, type);


logger.Timestamp("Data types done.");

MemberFunction optimizeDevice = new("OptimizeDeviceFunctions", PrimitiveBeefType.Void);
MemberFunction mapFunctions = new("MapInstanceFunctions", PrimitiveBeefType.Void);
deviceHandel.Fields.Add(optimizeDevice);
instanceHandel.Fields.Add(mapFunctions);

await Task.WhenAll(tasks);
logger.Timestamp("Sync enums and datatypes done.");
foreach (XmlNode node in commands)
{
    var proto = node.SelectSingleNode("proto");
    if (proto is not null)
    {
        var functionName = proto.SelectSingleNode("name").InnerText;
        var returnType = proto.SelectSingleNode("type").InnerText;

        Dictionary<string, int> paramNameIndex = new();
        List<ParamInfo> paramInfos = new();
        List<ParamInfo> reqParams = new();
        List<ParamInfo> optParams = new();

        int paramIndex = 0;
        foreach (XmlNode param in node.SelectNodes("param"))
        {
            paramNameIndex.Add(param.SelectSingleNode("name").InnerText, paramIndex++);
            HandleParam(param, out var info);
            paramInfos.Add(info);
            if (info.IsOptional)
                optParams.Add(info);
            else
                reqParams.Add(info);
        }

        Function function = null;
        FunctionCall staticFunctionCall;
        if (functionName != "vkGetInstanceProcAddr" && functionName != "vkGetDeviceProcAddr" && functionName != "vkCreateInstance")
        {
            FunctionDefinition functionDefinition = new FunctionDefinition(functionName, Namespace) { 
                ReturnType = TypeTranslation[returnType] 
            };
            functionDefinition.Add(Attrib.NoShow);

            foreach (var info in paramInfos)
                functionDefinition.Parameters.Add(new RefArgument(ParamTranslation(info.Name), info.Type, info.RefType));


            Field functionField = new Field(VkLowerToBeefTranslation(functionName) + "FunctionPtr", functionDefinition.GetBeefType())
            {
                IsStatic = true,
            };
            functionField.Add(Attrib.NoShow);
            FunctionPointerCall call = new FunctionPointerCall(functionField, functionDefinition);
            call.PassGenericRange(functionDefinition.GenericArguments);
            call.PassArgumentRange(functionDefinition.Parameters);
            function = new StaticFunction(functionName, TypeTranslation[returnType])
            {
                Parameters = functionDefinition.Parameters,
                GenericArguments = functionDefinition.GenericArguments,
                CodeScope = new ImmediateReturn(call),
            };
            Namespace.Definitions.Add(functionDefinition);
            VulkanDefinitionBlock.Lines.Add(functionField);

            if(function.Parameters.Count > 0 && function.Parameters[0].Type.Name == "Device")
            {
                optimizeDevice.CodeScope.AddLogic(new CustomLogic($"{functionField.Name} = (.)GetProcAddr(\"{functionName}\")"));
            }
            mapFunctions.CodeScope.AddLogic(new CustomLogic($"{functionField.Name} = (.)GetInstanceProcAddr(\"{functionName}\", this)"));


        }
        else
        {
            function = new ExternalFunction(functionName, TypeTranslation[returnType], functionName)
            {
                Attrib.NoShow
            };


            foreach (var info in paramInfos)
                function.Parameters.Add(new RefArgument(ParamTranslation(info.Name), info.Type, info.RefType));
        }

        VulkanDefinitionBlock.Lines.Add(function);

        //function.Attributes.Add(new Attrib("Import"));

        staticFunctionCall = new StaticFunctionCall(VulkanDefinitionBlock.Context, function);
        staticFunctionCall.PassGenericRange(function.GenericArguments);
        staticFunctionCall.PassArgumentRange(function.Parameters);

        if (returnType == "VkResult")
        {
            var staticFunction = new StaticFunction(functionName, TypeTranslation[returnType])
            {
                Parameters = function.Parameters,
                GenericArguments = function.GenericArguments,
                CodeScope = Scope.Create(scope =>
                {
                    Variable variable = new("result", TypeTranslation[returnType]);

                    scope.Add(new Preprocessor("#if DEBUG_VULKAN_RESULT"));
                    scope.Add(new DeclareLocal(variable, staticFunctionCall));
                    scope.Add(new CustomLogic($"Console.ForegroundColor = .Gray"));
                    scope.Add(new CustomLogic($"Console.Write(\"{functionName}: \")"));
                    scope.Add(new CustomLogic($"if(result < 0) Console.ForegroundColor = .DarkRed"));
                    scope.Add(new CustomLogic($"else if(result > 0) Console.ForegroundColor = .DarkYellow"));
                    scope.Add(new CustomLogic($"else Console.ForegroundColor = .DarkGreen"));
                    scope.Add(new CustomLogic($"Console.WriteLine(Enum.EnumToString(typeof(Vulkan.Result), ..scope .(), (.)result))"));
                    scope.Add(new CustomLogic($"Console.ForegroundColor = .Gray"));
                    scope.Add(new Return(variable));
                    scope.Add(new Preprocessor("#else"));
                    scope.Add(new Return(staticFunctionCall));
                    scope.Add(new Preprocessor("#endif"));
                }),
            };
            staticFunction.Add(Attrib.NoShow);
            VulkanDefinitionBlock.Lines.Add(staticFunction);

            function.Name += "External";
            function.Access = Access.Private;

            function = staticFunction;
            
        }

        string funcName = VkLowerToBeefTranslation(functionName);

        if (optParams.Count > 0)
        {
            paramNameIndex.Clear();
            paramInfos.Clear();
            paramIndex = 0;
            foreach (var param in reqParams)
            {
                paramInfos.Add(param);
                paramNameIndex.Add(param.Name, paramIndex++);
            }
            foreach (var param in optParams)
            {
                paramInfos.Add(param);
                paramNameIndex.Add(param.Name, paramIndex++);
            }
            StaticFunction optFunction = new(VkLowerToBeefTranslation(functionName), TypeTranslation[returnType]);
            VulkanDefinitionBlock.Lines.Add(optFunction);

            foreach (var info in reqParams)
                optFunction.Parameters.Add(new RefArgument(ParamTranslation(info.Name), info.Type, info.RefType));
            foreach (var info in optParams)
                optFunction.Parameters.Add(new OptionalArgument(ParamTranslation(info.Name), info.Type, new ConstValue("default", info.Type)));

            StaticFunctionCall callExternal = new(Namespace, function);
            callExternal.PassArgumentRange(function.Parameters);

            optFunction.CodeScope = new ImmediateReturn(callExternal);

            TryCreateConstArrayFunc(optFunction, paramNameIndex);
            TryCreateMemberFunc(optFunction);

            //function.Name = "Vk" + function.Name;
        }
        else
        {
            TryCreateConstArrayFunc(function, paramNameIndex);
            TryCreateMemberFunc(function);
        }
        
        void TryCreateConstArrayFunc(IFunction function, Dictionary<string, int> paramNameToIndex)
        {
            Dictionary<int, int> arrayLinkedValues = new();

            foreach (XmlNode param in node.SelectNodes("./param[@len]"))
            {
                if (paramNameToIndex.TryGetValue(param.Attributes["len"].Value, out var lenParamIndex))
                {
                    int paramIndex = paramNameToIndex[param.SelectSingleNode("name").InnerText];
                    if (paramInfos[lenParamIndex].Type.Name != "*" && paramInfos[paramIndex].BaseType !=  PrimitiveBeefType.Void) // Count value is not pointer
                        arrayLinkedValues.Add(paramIndex, lenParamIndex);
                }
            }


            if (arrayLinkedValues.Count > 0)
            {
                StaticFunction constArrayFunction = new(VkLowerToBeefTranslation(functionName), function.ReturnType);
                VulkanDefinitionBlock.Lines.Add(constArrayFunction);

                StaticFunctionCall beefInvoktion = new(Namespace, function);
                IScope initScope = constArrayFunction.CodeScope;// new Scope() { Attributes = new() { Attrib.IgnoreErrors } };
                for (int k = 0; k < function.Parameters.Count; k++)
                {
                    if (arrayLinkedValues.TryGetValue(k, out var countParamIndex))
                    {
                        var arg = function.Parameters[k];
                        RefArgument newArg = new(arg.Name, arg.Type.Underlying.ConstArray(function.Parameters[countParamIndex].Name), paramInfos[k].ArrayRef);
                        constArrayFunction.Parameters.Add(newArg);
                        beefInvoktion.PassArgument(newArg.Refrence());

                        if (paramInfos[k].ArrayRef == RefType.Out)
                            initScope.AddLogic(new Assign(newArg, new ConstValue("?", newArg.Type)));
                    }
                    else if (arrayLinkedValues.ContainsValue(k))
                    {
                        if (paramInfos[k].BaseType != paramInfos[k].Type)
                        {
                            GenericConstParameter generic = new(paramInfos[k].Name, paramInfos[k].Type);
                            constArrayFunction.GenericArguments.Add(generic);
                            beefInvoktion.PassArgument(generic);
                        }
                        else
                        {
                            GenericConstParameter generic = new(paramInfos[k].Name, paramInfos[k].Type);
                            constArrayFunction.GenericArguments.Add(generic);
                            beefInvoktion.PassArgument(generic);
                        }
                    }
                    else
                    {
                        Variable newArg = function.Parameters[k] switch
                        {
                            RefArgument refArg => new RefArgument(refArg.Name, refArg.Type, refArg.RefrenceValue),
                            _ => new Variable(function.Parameters[k].Name, function.Parameters[k].Type),
                        };
                        constArrayFunction.Parameters.Add(newArg);
                        beefInvoktion.PassArgument(newArg);
                    }
                }

                if (constArrayFunction.ReturnType == PrimitiveBeefType.Void)
                    initScope.AddLogic(beefInvoktion);
                else
                    initScope.AddLogic(new Return(beefInvoktion));

                //constArrayFunction.CodeScope.AddLogic(initScope);

                TryCreateMemberFunc(constArrayFunction);
            }
        }

        void TryCreateMemberFunc(IFunction function)
        {

            if (function.Parameters.Count > 0 && Handles.TryGetValue(function.Parameters[0].Type, out var handle))
            {
                if (funcName.StartsWith("Destroy"))
                    funcName = "Destroy";
                else if (funcName.StartsWith("Cmd"))
                    funcName = funcName.Substring(3);
                else if (funcName.StartsWith("Allocate"))
                    funcName = "Allocate";

                if ((funcName.StartsWith("Get") || funcName.StartsWith("Enumerate")) && function.Parameters.Count == 3 && function.Parameters[1].Type.Underlying is not null && function.Parameters[1].Type.Underlying.Name.StartsWith("uint") && function.Parameters[2].Type.Name == "*")
                {
                    {
                        Variable listArgument = new("list", new BType("System.Collections.List", null).Generic(function.Parameters[2].Type.Underlying));
                        Variable local = new("count", function.Parameters[1].Type.Underlying);
                        StaticFunctionCall getArrayLengthInvoktion = new(Namespace, function)
                        {
                            StartArguments = new[]
                            {
                        (IValue)new ConstValue("this", function.Parameters[0].Type),
                        local.Refrence(),
                        new ConstValue("null", function.Parameters[2].Type),
                        },
                            StartGenerics = function.GenericArguments.ToArray(),
                        };
                        StaticFunctionCall getArrayDataInvoktion = new(Namespace, function)
                        {
                            StartArguments = new[]
                            {
                        (IValue)new ConstValue("this", function.Parameters[0].Type),
                        local.Refrence(),
                        listArgument.AccessField("Ptr", function.Parameters[2].Type),
                        },
                            StartGenerics = function.GenericArguments.ToArray(),
                        };
                        MemberFunction memberFunction = new(funcName.Replace(function.Parameters[0].Type.Name, ""), function.ReturnType)
                        {
                            GenericArguments = new(function.GenericArguments),
                            Parameters = new()
                            {
                                listArgument
                            },
                        };

                        memberFunction.CodeScope.AddLogic(DeclareLocal.Uninitialized(local));
                        memberFunction.CodeScope.AddLogic(getArrayLengthInvoktion);
                        memberFunction.CodeScope.AddLogic(new Assign(listArgument.AccessField("Count", PrimitiveBeefType.Int64), local));
                        if (memberFunction.ReturnType == PrimitiveBeefType.Void)
                            memberFunction.CodeScope.AddLogic(getArrayDataInvoktion);
                        else
                            memberFunction.CodeScope.AddLogic(new Return(getArrayDataInvoktion));
                        handle.Fields.Add(memberFunction);
                    }
                    {
                        Variable array = new("array", function.Parameters[2].Type.Underlying.Array());
                        Variable local = new("count", function.Parameters[1].Type.Underlying);
                        StaticFunctionCall getArrayLengthInvoktion = new(Namespace, function)
                        {
                            StartArguments = new[]
                            {
                        (IValue)new ConstValue("this", function.Parameters[0].Type),
                        local.Refrence(),
                        new ConstValue("null", function.Parameters[2].Type),
                        },
                            StartGenerics = function.GenericArguments.ToArray(),
                        };
                        StaticFunctionCall getArrayDataInvoktion = new(Namespace, function)
                        {
                            StartArguments = new[]
                            {
                        (IValue)new ConstValue("this", function.Parameters[0].Type),
                        local.Refrence(),
                        array.AccessField("CArray()", function.Parameters[2].Type),
                        },
                            StartGenerics = function.GenericArguments.ToArray(),
                        };
                        MemberFunction memberFunction = new(funcName.Replace(function.Parameters[0].Type.Name, ""), new BType("mixin", null))
                        {
                            GenericArguments = new(function.GenericArguments),
                        };

                        memberFunction.CodeScope.AddLogic(DeclareLocal.Uninitialized(local));
                        memberFunction.CodeScope.AddLogic(getArrayLengthInvoktion);
                        memberFunction.CodeScope.AddLogic(new DeclareLocal(array,  new AllocateArray("scope:mixin", local)));
                        memberFunction.CodeScope.AddLogic(getArrayDataInvoktion);
                        memberFunction.CodeScope.AddLogic(new MixinReturn(array));
                        handle.Fields.Add(memberFunction);
                    }
                }

                CreateMemberFunc(function, funcName);
            }

            // Add Member command
            void CreateMemberFunc(IFunction function, string funcName)
            {
                StaticFunctionCall beefInvoktion = new(Namespace, function)
                {
                    StartArguments = new[]
                    {
                        new ConstValue("this", function.Parameters[0].Type),
                    },
                    StartGenerics = function.GenericArguments.ToArray(),
                };
                MemberFunction memberFunction = new(funcName.Replace(function.Parameters[0].Type.Name, ""), function.ReturnType)
                {
                    GenericArguments = new(function.GenericArguments),
                    Parameters = new(function.Parameters.Skip(1)),
                };
                beefInvoktion.PassArgumentRange(function.Parameters.Skip(1));
                memberFunction.CodeScope = new ImmediateReturn(beefInvoktion);
                handle.Fields.Add(memberFunction);
            }
        }
    }
}
logger.Timestamp("Functions done.");

foreach (var dataType in Handles.Values)
{
    List<MemberFunction> newMemberFuncs = new();
    foreach (var field in dataType.Fields)
    {
        if (field is MemberFunction memberFunc && memberFunc.Parameters.Count >= 1)
        {
            if (memberFunc.Parameters[0] is RefArgument refArg)
            {
                if (createInfoFunctions.TryGetValue(refArg.Type, out var createFunction))
                {
                    if (memberFunc.CodeScope is ImmediateReturn immediateReturn && immediateReturn.Value is StaticFunctionCall memberFunctionCall)
                    {
                        if(createFunction.CodeScope is ImmediateReturn immediateReturn2 && immediateReturn2.Value is Initilizer initilizer)
                        {
                            HashSet<string> argNames = new();
                            MemberFunction newFunc = new(memberFunc.Name, memberFunc.ReturnType);
                            newFunc.GenericArguments.AddRange(memberFunc);
                            bool first = true;
                            foreach (var item in memberFunc.Parameters)
                            {
                                if (!first && item is not OptionalArgument)
                                    newFunc.Parameters.Add(item);
                                first = false;
                            }
                            foreach (var item in createFunction.Parameters)
                            {
                                if (argNames.Contains(item.Name))
                                {
                                    if (item is OptionalArgument op)
                                        newFunc.Parameters.Add(op with { Name = $"{op.Name}2" });
                                    else if (item is RefArgument r)
                                        newFunc.Parameters.Add(r with { Name = $"{r.Name}2" });
                                    else if(item is Variable v)
                                        newFunc.Parameters.Add(v with { Name = $"{v.Name}2" });
                                }
                                else
                                    newFunc.Parameters.Add(item);
                            }
                            foreach (var item in memberFunc.Parameters)
                            {
                                if (item is OptionalArgument)
                                    newFunc.Parameters.Add(item);
                            }

                            StaticFunctionCall newCall = new(memberFunctionCall.Context, memberFunctionCall.Function);
                            memberFunctionCall.Arguments.CopyTo(newCall.Arguments, 0);
                            memberFunctionCall.GenericArgument.CopyTo(newCall.GenericArgument, 0);
                            newCall.Arguments[1] = new SingleLineInitilizer(initilizer.Type) { Values = new(initilizer.Values) };

                            newFunc.CodeScope = new ImmediateReturn(newCall);
                            newMemberFuncs.Add(newFunc);
                        }
                    }
                }
            }
        }
    }
    dataType.Fields.AddRange(newMemberFuncs);
}

StringBuilder sb = new();
beefFile.Write(sb);
File.WriteAllText("Vulkan.bf", sb.ToString());
//Process.Start("notepad.exe", "Vulkan.bf");
logger.Timestamp("Write to file");
totalTimeLogger.Timestamp("Done.");

DataDefinition CreateStruct(XmlNode node)
{
    XmlAttributeCollection attribs = node.Attributes;
    string vkValue = attribs["name"].Value;
    string beefValue = VkLowerToBeefTranslation(vkValue);
    DataDefinition dataType = new(beefValue, Namespace)
    {
        Attributes = new()
        {
            Attrib.CRepr,
            generatedStruct,
        }
    };
    Namespace.Definitions.Add(dataType);
    var beefType = dataType.GetBeefType();

    TypeTranslation[vkValue] = beefType;
    DataTypes.Add((node, dataType, beefType));

    return dataType;
}

void InitializeDataType(XmlNode node, DataDefinition dataType, BType beefType)
{
    var memberNodes = node.SelectNodes("member");
    var memberInfos = new MemberInfo[memberNodes.Count];
    var members = new Field[memberNodes.Count];
    Dictionary<string, int> memberNameToIndex = new();

    HashSet<Field> reqFields = new();
    HashSet<Field> optFields = new();
    HashSet<Property> reqProps = new();
    HashSet<Property> optProps = new();

    int memberIndex = 0;
    foreach (XmlNode member in memberNodes)
    {
        HandleField(member, out memberInfos[memberIndex]);
        memberNameToIndex[memberInfos[memberIndex].Name] = memberIndex;

        var mem = members[memberIndex] = new Field(FieldNameTranslation(memberInfos[memberIndex].Name), memberInfos[memberIndex].Type);
        dataType.Fields.Add(mem);
        if (memberInfos[memberIndex].DefaultValue is not null)
            members[memberIndex].InitialValue = new ConstValue("." + memberInfos[memberIndex].DefaultValue, memberInfos[memberIndex].Type);

        if (memberInfos[memberIndex].Optional)
            optFields.Add(members[memberIndex]);
        else
            reqFields.Add(members[memberIndex]);

        memberIndex += 1;
    }

    Dictionary<int, List<int>> arrayLinkedValues = new();

    foreach (XmlNode member in node.SelectNodes("./member[@len]"))
    {
        int ptrIndex = memberNameToIndex[member.SelectSingleNode("name").InnerText];
        if (memberNameToIndex.TryGetValue(new(member.Attributes["len"].Value.TakeWhile((c) => c != ',').ToArray()), out var lenMemberIndex) && members[ptrIndex].Type.BaseType != PrimitiveBeefType.Void)
        {
            if (arrayLinkedValues.TryGetValue(lenMemberIndex, out var ptrList))
                ptrList.Add(ptrIndex);
            else
                arrayLinkedValues[lenMemberIndex] = new() { ptrIndex };
        }
    }

    HashSet<int> spanFields = new();
    HashSet<int> ignore = new();

    foreach (var kvp in arrayLinkedValues)
    {
        var lenMember = members[kvp.Key];
        if (kvp.Value.Count == 1)
        {
            var fieldIndex = kvp.Value[0];
            var fieldMember = members[fieldIndex] with { Type = members[fieldIndex].Type.Underlying };
            BType listType = beefSpan.Generic(fieldMember.Type);

            Property prop = new(fieldMember.Name.ClearPointerPInStartOfName(), listType);
            dataType.Fields.Add(prop);
            var setCountOp = new Assign(lenMember, new ConstValue($"(.)value.Length", PrimitiveBeefType.Int64));
            prop.Set = new Scope();
            prop.Set.AddLogic(setCountOp);

            var setOp = new Assign(fieldMember, new ConstValue($"(.)value.Ptr", fieldMember.Type));
            prop.Set.AddLogic(setOp);

            optFields.Remove(members[fieldIndex]);
            optFields.Remove(lenMember);
            reqFields.Remove(members[fieldIndex]);
            reqFields.Remove(lenMember);
            if (memberInfos[fieldIndex].Optional)
            {
                optProps.Add(prop);
            }
            else
            {
                reqProps.Add(prop);
            }
        }
        else
        {
            //dataType.AddDataType(lenMember.Name.Replace("Count", ""), out var spanStruct);
            //spanStruct.Access = "public ";
            //BType listType = beefSplitList.Generic(spanStruct.GetBeefType());

            //dataType.AddProperty(spanStruct.Name, listType, out var prop);
            //var setCountOp = new Operation(lenMember);
            //setCountOp.Set(new ConstValue($"(.)value.Count", PrimitiveBeefType.Int64));
            //prop.Set = new Scope();
            //prop.Set.AddLogic(setCountOp);

            //bool isFirst = true;

            //foreach (var fieldIndex in kvp.Value)
            //{
            //    var fieldMember = members[fieldIndex] with { Type = members[fieldIndex].Type.Underlying };
            //    spanStruct.Fields.Add(fieldMember);
            //    var setOp = new Operation(fieldMember);
            //    setOp.Set(new ConstValue($"(.)value.Data.{fieldMember.Name}{(isFirst ? "" : ".Ptr")}", fieldMember.Type));
            //    prop.Set.AddLogic(setOp);
            //    isFirst = false;
            //}
        }
    }

    {

        if (dataType.Attributes.Any(attrib => attrib == Attrib.Union))
        {
            foreach(var req in reqFields)
            {
                StaticFunction createFunc = new(req.Name, beefType);
                dataType.Fields.Add(createFunc);
                var init = new Initilizer(createFunc.ReturnType);
                createFunc.CodeScope = new ImmediateReturn(init);
                if (req.InitialValue is null)
                {
                    createFunc.Parameters.Add(new Variable(req.Name, req.Type));
                    init.Values.Add(new(req, req));
                }
            }
        }
        else
        {
            StaticFunction createFunc = new(dataType.Name.Replace("CreateInfo", ""), beefType);
            dataType.Fields.Add(createFunc);
            var init = new Initilizer(createFunc.ReturnType);
            createFunc.CodeScope = new ImmediateReturn(init);
            foreach (var req in reqFields)
            {
                if (req.InitialValue is null)
                {
                    createFunc.Parameters.Add(new Variable(req.Name, req.Type));
                    init.Values.Add(new(req, req));
                }
            }
            foreach (var req in reqProps)
            {
                createFunc.Parameters.Add(new Variable(req.Name, req.Type));
                init.Values.Add(new(req, req));
            }
            foreach (var opt in optFields)
            {
                createFunc.Parameters.Add(new OptionalArgument(opt.Name, opt.Type, new ConstValue("default", opt.Type)));
                init.Values.Add(new(opt, opt));
            }
            foreach (var opt in optProps)
            {
                createFunc.Parameters.Add(new OptionalArgument(opt.Name, opt.Type, new ConstValue("default", opt.Type)));
                init.Values.Add(new(opt, opt));
            }
            StaticFunction createFuncRedirect = createFunc with { Name = "Create" };
            StaticFunctionCall call = new(dataType, createFunc);
            call.PassArgumentRange(createFunc.Parameters);
            call.PassGenericRange(createFunc.GenericArguments);
            createFuncRedirect.CodeScope = new ImmediateReturn(call);
            dataType.Fields.Add(createFuncRedirect);
            createInfoFunctions.Add(beefType, createFunc);
        }
    }
}

void HandleParam(XmlNode param, out ParamInfo info)
{
    var arrayRef = RefType.None;
    var itemRef = RefType.None;
    var nameNode = param.SelectSingleNode("name");
    var typeNode = param.SelectSingleNode("type");
    var beefDataType = PrimitiveBeefType.Void;
    if (TypeTranslation.TryGetValue(typeNode.InnerText, out var realType))
        beefDataType = realType;
    var beefPointerType = beefDataType;

    var arrayNode = nameNode.NextSibling;
    var pointerNode = typeNode.NextSibling;

    int pointerCount = pointerNode.InnerText.Count((c) => c == '*');

    var constPtrNode = typeNode.PreviousSibling;

    if (pointerCount == 1 && param.Attributes["optional"] is null)
    {
        if(param.Attributes["len"] is null && beefDataType != PrimitiveBeefType.Void)
        {
            pointerCount = 0;
            itemRef = (constPtrNode?.InnerText?.Contains("const") ?? false) ? RefType.In : RefType.Out;
        }
        else
        {
            arrayRef = (constPtrNode?.InnerText?.Contains("const") ?? false) ? RefType.In : RefType.Out;
        }

    }

    while (pointerCount > 0)
    {
        beefPointerType = beefPointerType.Ptr();
        pointerCount -= 1;
    }

    ConstArrayTransformation(ref beefPointerType, arrayNode);

    info = new(nameNode.InnerText, beefDataType, beefPointerType, arrayRef, itemRef, param.Attributes["optional"]?.Value == "true");
}

void ConstArrayTransformation(ref BType beefType, XmlNode node)
{
    if (node?.InnerText == "[")
    {
        var constNode = node.NextSibling;
        beefType = beefType.ConstArray(VkUpperToBeefTranslation(constNode.InnerText));
        ConstArrayTransformation(ref beefType, constNode.NextSibling.NextSibling);
    }
    else if (node?.InnerText.StartsWith("[") ?? false)
    {
        var array = node.InnerText.Split('[', StringSplitOptions.RemoveEmptyEntries);
        foreach(var item in array)
        {
            beefType = beefType.ConstArray(item.TrimEnd(']'));
        }
        ConstArrayTransformation(ref beefType, node.NextSibling);
    }
}

void HandleField(XmlNode param, out MemberInfo info)
{
    var nameNode = param.SelectSingleNode("name");
    var typeNode = param.SelectSingleNode("type");
    var beefType = PrimitiveBeefType.Void;
    if (TypeTranslation.TryGetValue(typeNode.InnerText, out var realType))
        beefType = realType;
    else
        ;

    var arrayNode = nameNode.NextSibling;
    var pointerNode = typeNode.NextSibling;

    int pointerCount = pointerNode.InnerText.Count((c) => c == '*');

    while (pointerCount > 0)
    {
        beefType = beefType.Ptr();
        pointerCount -= 1;
    }

    ConstArrayTransformation(ref beefType, arrayNode);

    string defaultValue = param.Attributes["values"]?.Value;
    if (defaultValue is not null)
        defaultValue = enumsAdded.Contains(defaultValue) ? FixEnumName(defaultValue, "StructureType", out _) : null;

    info = new(nameNode.InnerText, beefType.BaseType, beefType, param.Attributes["optional"]?.Value == "true", defaultValue);
}

string FixEnumName(string name, string enumStructName, out string bTag)
{
    bTag = null;
    if (enumStructName == "Format")
        return name.Replace("VK_FORMAT_", "");
    string beefName = VkUpperToBeefTranslation(name);

    int beefNameTagIndex = 0;
    int enumNameTagIndex = 0;
    while (beefName.Length > beefNameTagIndex && char.IsLower(beefName[beefName.Length - ++beefNameTagIndex])) ;
    while (enumStructName.Length > enumNameTagIndex && char.IsUpper(enumStructName[enumStructName.Length - ++enumNameTagIndex])) ;
    enumNameTagIndex -= 1;

    bTag = beefName.Substring(beefName.Length - beefNameTagIndex, beefNameTagIndex).ToUpper();
    string eTag = enumStructName.Substring(enumStructName.Length - enumNameTagIndex, enumNameTagIndex).ToUpper();
    if (tag.Contains(bTag))
    {
        beefName = beefName.Substring(0, beefName.Length - beefNameTagIndex);
    }
    if (tag.Contains(eTag))
    {
        beefName = beefName.Replace(enumStructName.Replace(eTag, "").Replace("FlagBits", ""), "");
    }
    else
        beefName = beefName.Replace(enumStructName.Replace("FlagBits", ""), "");

    beefName = beefName == "" ? name : beefName;
    if (char.IsNumber(beefName[0]))
        beefName = "_" + beefName;
    return beefName;
}
string FixEnumFieldName(string name, string enumStructName)
{
    string beefName = FixEnumName(name, enumStructName, out string bTag);
    string identity = beefName;
    if (enumNameUsed.Contains(identity) && tag.Contains(bTag))
        beefName += bTag;
    enumNameUsed.Add(identity);
    return beefName;
}


static class Help
{
    public static string VkLowerToBeefTranslation(string str)
    {
        StringBuilder sb = new();
        return sb.WriteVkLowerAsBeef(str).ToString();
    }
    public static string FieldNameTranslation(string str)
    {
        StringBuilder sb = new();
        return sb.WriteFieldName(str).ToString();
    }
    public static string ParamTranslation(string str) => str == "function" ? "func" : str;

    public static string VkUpperToBeefTranslation(string str)
    {
        StringBuilder sb = new();
        return sb.WriteVkUpperAsBeef(str).ToString();
    }

    public static string ClearPointerPInStartOfName(this string str)
    {
        for(int k = 0; k < str.Length; k++)
        {
            char c = str[k];
            if (char.ToUpper(c) == 'P')
            {
                continue;
            }
            else if(char.IsUpper(c))
            {
                return str.Substring(k);
            }
            else
            {
                if (k == 0)
                    return str;
                else
                    return str.Substring(k - 1);
            }
        }
        return str;
    }
}

class Logger
{
    public Stopwatch Stopwatch = new();
    public Action<string> Output = Console.WriteLine;
    public Logger() => Stopwatch.Start();

    public void Timestamp(string info)
    {
        Stopwatch.Stop();
        Output($"{info}: {Stopwatch.ElapsedMilliseconds} ms");
        Stopwatch.Restart();
    }
}

record MemberInfo(string Name, BType BaseType, BType Type, bool Optional, string? DefaultValue);
record ParamInfo(string Name, BType BaseType, BType Type, RefType ArrayRef, RefType RefType, bool IsOptional);