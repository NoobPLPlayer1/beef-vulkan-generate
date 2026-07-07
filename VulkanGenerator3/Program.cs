using BeefConstruct;
using System.Diagnostics;
using System.Net;
using System.Reflection.Metadata;
using System.Xml;
using System.Xml.Linq;
using static Help;
using static System.Net.Mime.MediaTypeNames;
using static ProgramData;
using System.Runtime.Intrinsics.Arm;
using System.Collections.Generic;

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

var convertFromString = new StaticFunction("operator Self", PrimitiveBeefType.Implicit);
convertFromString.Parameters.Add(new Variable("str",PrimitiveBeefType.String));
convertFromString.CodeScope = new ImmediateReturn(new ConstValue("Self() { string = str }", PrimitiveBeefType.Self));
DataDefinition InstanceExtensionsClass = new("InstanceExtension", Namespace)
{
    Type = DataType.Struct,
};
InstanceExtensionsClass.Fields.Add(new Field("string", PrimitiveBeefType.Char8.Ptr()));
InstanceExtensionsClass.Fields.Add(convertFromString);
DataDefinition InstanceLayerClass = new("InstanceLayers", Namespace)
{
    Type = DataType.Struct,
};
InstanceLayerClass.Fields.Add(new Field("string", PrimitiveBeefType.Char8.Ptr()));
InstanceLayerClass.Fields.Add(convertFromString);
DataDefinition DeviceExtensionsClass = new("DeviceExtension", Namespace)
{
    Type = DataType.Struct,
};
DeviceExtensionsClass.Fields.Add(new Field("string", PrimitiveBeefType.Char8.Ptr()));
DeviceExtensionsClass.Fields.Add(convertFromString);
DataDefinition EvaluationClass = new("Evaluation", Namespace)
{
    IsStatic = true,
    Type = DataType.Class,
};
CaseEnumGroup vulkanVersions = new("EvaluationVulkanVersion", PrimitiveBeefType.UInt32, Namespace);

StaticBlock VulkanDefinitionBlock = new(Namespace);
Namespace.Definitions.Add(ConstantsClass);
Namespace.Definitions.Add(InstanceExtensionsClass);
Namespace.Definitions.Add(InstanceLayerClass);
Namespace.Definitions.Add(DeviceExtensionsClass);
Namespace.Definitions.Add(VulkanDefinitionBlock);
Namespace.Definitions.Add(vulkanVersions);
Namespace.Definitions.Add(EvaluationClass);
Dictionary<string, BType> TypeTranslation = new(PrimitiveBeefType.Translation);
List<(XmlNode Node, DataDefinition TypeDef, BType Type)> DataTypes = new();
Dictionary<BType, DataDefinition> Handles = new();
Dictionary<string, BType> aliasType = new();
Dictionary<string, Field> extensionFunctionPointers = new();
Dictionary<string, List<DataDefinition>> structExtends = new();
Dictionary<DataDefinition, DataDefinition> extensionStruct = new();
Dictionary<string, VersionExpression> versionInfo = new();
Dictionary<string, Field> versionDepField = new();
Dictionary<string, Field> versionDepField2 = new();
int maxExtensionNumber = 0;

var tags = document.SelectSingleNode("/registry/tags");
var constants = document.SelectSingleNode("/registry/enums[@name='API Constants']");
var types = document.SelectSingleNode("/registry/types");
var extensions = document.SelectNodes("/registry/extensions/extension[not(@supported='disabled')]");
var features = document.SelectNodes("/registry/feature");
var enumGroups = document.SelectNodes("/registry/enums[not(@name='API Constants') and not(@api='vulkansc')]");
var commands = document.SelectNodes("/registry/commands/command[not(@api='vulkansc')]");

var structs = types.SelectNodes("./type[@category='struct' and not(@api='vulkansc')]");
var emptyBitFlags = types.SelectNodes("./type[not(@requires or @alias) and @category='bitmask' and not(@api='vulkansc')]");
var bitFlags = types.SelectNodes("./type[@requires and @category='bitmask' and not(@api='vulkansc')]");
var bitFlagAlias = types.SelectNodes("./type[@bitvalues and @category='bitmask' and not(@api='vulkansc')]");
var alias = types.SelectNodes("./type[@alias and @name and not(@api='vulkansc')]");
var handles = types.SelectNodes("./type[@category='handle' and not(@alias) and not(@api='vulkansc')]");
var unions = types.SelectNodes("./type[@category='union' and not(@api='vulkansc')]");
var funcpointers = types.SelectNodes("./type[@category='funcpointer' and not(@api='vulkansc')]");

var constValues = constants.SelectNodes("./enum[@value and not(@api='vulkansc')]");
var constAlias = constants.SelectNodes("./enum[@alias and not(@api='vulkansc')]");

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

    foreach (XmlNode child in node.SelectNodes($"./enum[@value and not(@api='vulkansc')]"))
    {
        enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue(child.Attributes["value"].Value, PrimitiveBeefType.UInt32), out _);
        enumsAdded.Add(child.Attributes["name"].Value);
    }
    foreach (XmlNode child in node.SelectNodes($"./enum[@bitpos and not(@api='vulkansc')]"))
    {
        enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue($"(.)1 << {child.Attributes["bitpos"].Value}", PrimitiveBeefType.UInt32), out _);
        enumsAdded.Add(child.Attributes["name"].Value);
    }
    foreach (XmlNode feature in features)
        foreach (XmlNode child in feature.SelectNodes($"./require/enum[@extends='{vkEnumGroupName}' and @offset and not(@api='vulkansc')]"))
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
        foreach (XmlNode child in ext.SelectNodes($"./require/enum[@extends='{vkEnumGroupName}' and @offset and not(@api='vulkansc')]"))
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
    foreach (XmlNode child in node.SelectNodes($"../feature/require/enum[@extends='{vkEnumGroupName}' and @value and not(@api='vulkansc')] | ../extensions/extension/require/enum[@extends='{vkEnumGroupName}' and @value]"))
    {
        if (!enumsAdded.Contains(child.Attributes["name"].Value))
        {
            enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue(child.Attributes["value"].Value, PrimitiveBeefType.UInt32), out _);
            enumsAdded.Add(child.Attributes["name"].Value);
        }
    }
    foreach (XmlNode child in node.SelectNodes($"../feature/require/enum[@extends='{vkEnumGroupName}' and @bitpos and not(@api='vulkansc')] | ../extensions/extension/require/enum[@extends='{vkEnumGroupName}' and @bitpos]"))
    {
        if (!enumsAdded.Contains(child.Attributes["name"].Value))
        {
            enumType.AddField(FixEnumFieldName(child.Attributes["name"].Value, VkLowerToBeefTranslation(vkEnumGroupName)), new ConstValue($"(.)1 << {child.Attributes["bitpos"].Value}", PrimitiveBeefType.UInt32), out _);
            enumsAdded.Add(child.Attributes["name"].Value);
        }
    }
};
logger.Timestamp("Enums done.");

foreach (XmlNode extension in extensions)
{
    var number = int.Parse(extension.Attributes["number"].Value);
    ExtensionNumber[extension.Attributes["name"].Value] = number;
    ExtensionName[number] = extension.Attributes["name"].Value;
    maxExtensionNumber = Math.Max(number, maxExtensionNumber);
}

foreach (XmlNode extension in extensions)
{
    var requireNodes = extension.SelectNodes("require[not(@api='vulkansc')]");
    var extName = extension.Attributes["name"].Value;
    var extDepends = extension.Attributes["depends"]?.Value;

    foreach (XmlNode reqNode in requireNodes)
    {
        var itemDepends = reqNode.Attributes["depends"]?.Value;

        foreach (XmlNode node in reqNode)
        {
            if (node.Attributes["name"]?.Value is string str)
            {
                if(versionInfo.TryGetValue(str, out var value))
                {
                    var addItem = itemDepends is null ? "" : $"({itemDepends})+";
                    var addExt = extDepends is null ? "" : $"({extDepends})+";

                    value.AddOption("1,0",$"{addItem}{addExt}{extName}");
                }
                else
                {
                    var addItem = itemDepends is null ? "" : $"({itemDepends})+";
                    var addExt = extDepends is null ? "" : $"({extDepends})+";

                    VersionExpression newVersion = new();
                    newVersion.AddOption("1,0", $"{addItem}{addExt}{extName}");
                    versionInfo[str] = newVersion;
                }
            }
        }
    }
}

foreach (XmlNode feature in features)
{
    var requireNodes = feature.SelectNodes("require[not(@api='vulkansc')]");
    // Way to complex version system don't care...
    var versionNumber = feature.Attributes["number"].Value; 
    var versionString = "VULKAN_VERSION_" + versionNumber.Replace('.', '_');

    foreach (XmlNode reqNode in requireNodes)
    {
        foreach (XmlNode node in reqNode)
        {
            if (node.Attributes["name"]?.Value is string str)
            {
                var depends = reqNode.Attributes["depends"]?.Value?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

                if(versionInfo.TryGetValue(str, out var value))
                {
                    value.AddOption("1,0", versionString);
                    versionInfo[str] = value;
                }
                else
                {
                    VersionExpression newVersion = new();
                    newVersion.AddOption("1,0", versionString);
                    versionInfo[str] = newVersion;
                }
            }
        }
    }
}

foreach(var version in versionInfo)
{
    StringBuilder name = new();
    foreach(var d in version.Value.Dependencies)
    {
        var extNames = "Version" + d.VulkanVersion.Replace(",", "").Replace(" ", "") + "Dependency" + string.Join("_", d.Extensions.Select(n => n.ToString()));
        name.Append(extNames);
        Field depField = new(extNames, PrimitiveBeefType.UInt32.ConstArray(d.Extensions.Length))
        {
            Access = Access.Private,
            IsStatic = true,
            InitialValue = new ConstValue($"uint32[?]({string.Join(", ", d.Extensions.Select(n => n.ToString()))})", PrimitiveBeefType.UInt32.ConstArray(d.Extensions.Length))
        };
        if(versionDepField.TryAdd(extNames, depField))
            VulkanDefinitionBlock.Lines.Add(depField);
    }

    Field dep2Field = new("Req" + name.ToString(), PrimitiveBeefType.RequiredDependency.ConstArray(version.Value.Dependencies.Count))
    {
        Access = Access.Private,
        IsStatic = true,
        InitialValue = new ConstValue($".({string.Join(", ", version.Value.Dependencies.OrderByDescending(o => o.VulkanVersion).ThenBy(o => o.Extensions.Length).Select(d => $".() {{ MinVersion = .({d.VulkanVersion},), Extensions = {"Version" + d.VulkanVersion.Replace(",", "").Replace(" ", "") + "Dependency" + string.Join("_", d.Extensions.Select(n => n.ToString()))} }}"))})", PrimitiveBeefType.RequiredDependency.ConstArray(version.Value.Dependencies.Count))
    };

    if (versionDepField2.TryAdd(dep2Field.Name, dep2Field))
        VulkanDefinitionBlock.Lines.Add(dep2Field);
}

logger.Timestamp("Version tracking done.");

foreach (XmlNode child in extensions)
{
    var extType = child.Attributes["type"].Value;

    var requireNode = child.SelectSingleNode("require[not(@api='vulkansc')]");
    var versionNode = requireNode.SelectNodes("./enum[not(@api='vulkansc')]")[0];
    var nameNode = requireNode.SelectNodes("./enum[not(@api='vulkansc')]")[1];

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

    ExtensionsClass.Fields.Add(new Property(name, PrimitiveBeefType.Self) { Get = new ImmediateReturn(new ConstValue(nameValue, PrimitiveBeefType.Self)), IsStatic = true });
    ExtensionsClass.Fields.Add(new ConstField(name + "Version", new(version.ToString(), PrimitiveBeefType.UInt32)));
}

StringBuilder extensionVersionsNumberedName = new();
var extensionVersionsNumberedKeys = ExtensionNumber.Keys.ToArray();
for (int k = 0; k < maxExtensionNumber; k++)
{
    extensionVersionsNumberedName.Append('"');
    if (ExtensionName.TryGetValue(k, out var vkName))
    {
        var name = vkName;
        var author = name.Split('_')[1];

        var nameBegin = "VK_".Length + author.Length + "_".Length;
        var nameLength = name.Length - nameBegin;
        name = name.Substring(nameBegin, nameLength);
        name = VkUpperToBeefTranslation(name) + author.ToUpper();

        if (char.IsNumber(name[0]))
            name = "_" + name;

        if (InstanceExtensionsClass.Fields.Any(f => f.Name == name))
            extensionVersionsNumberedName.Append(vkName);
    }
    extensionVersionsNumberedName.Append('"');
    extensionVersionsNumberedName.Append(',');
}

Field extensionVersionsNumbered = new("InstanceExtensionFromNumber", PrimitiveBeefType.Char8.Ptr().ConstArray(maxExtensionNumber))
{
    IsStatic = true,
    InitialValue = new ConstValue($".({extensionVersionsNumberedName.ToString()})", PrimitiveBeefType.Char8.Ptr().ConstArray(maxExtensionNumber)),
    Access = Access.Private,
};
EvaluationClass.Fields.Add(extensionVersionsNumbered);

extensionVersionsNumberedName.Clear();
for (int k = 0; k < maxExtensionNumber; k++)
{
    extensionVersionsNumberedName.Append('"');

    if (ExtensionName.TryGetValue(k, out var vkName))
    {
        var name = vkName;
        var author = name.Split('_')[1];

        var nameBegin = "VK_".Length + author.Length + "_".Length;
        var nameLength = name.Length - nameBegin;
        name = name.Substring(nameBegin, nameLength);
        name = VkUpperToBeefTranslation(name) + author.ToUpper();

        if (char.IsNumber(name[0]))
            name = "_" + name;

        if (DeviceExtensionsClass.Fields.Any(f => f.Name == name))
            extensionVersionsNumberedName.Append(vkName);
    }
    extensionVersionsNumberedName.Append('"');
    extensionVersionsNumberedName.Append(',');
}

extensionVersionsNumbered = new("DeviceExtensionFromNumber", PrimitiveBeefType.Char8.Ptr().ConstArray(maxExtensionNumber))
{
    IsStatic = true,
    InitialValue = new ConstValue($".({extensionVersionsNumberedName.ToString()})", PrimitiveBeefType.Char8.Ptr().ConstArray(maxExtensionNumber)),
    Access = Access.Private,
};
EvaluationClass.Fields.Add(extensionVersionsNumbered);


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
    if(node.SelectSingleNode("name")?.InnerText is string str)
        TypeTranslation[str] = PrimitiveBeefType.VoidPtr;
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
    var realType = TypeTranslation[node.SelectSingleNode("type[not(@api='vulkansc')]").InnerText];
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
foreach (var (node, dataType, type) in DataTypes)
    AddExtensions(node, dataType, type);


logger.Timestamp("Data types done.");

MemberFunction optimizeDevice = new("OptimizeDeviceFunctions", PrimitiveBeefType.Void);
optimizeDevice.CodeScope.AddLogic(new CustomLogic("if(Evaluation.EvaluationMode) return"));
MemberFunction mapFunctions = new("MapInstanceFunctions", PrimitiveBeefType.Void);
mapFunctions.CodeScope.AddLogic(new CustomLogic("if(Evaluation.EvaluationMode) return"));
StaticFunction mapEvaluationFunctions = new("MapEvaluationFunctions", PrimitiveBeefType.Void);
EvaluationClass.Fields.Add(mapEvaluationFunctions);
deviceHandel.Fields.Add(optimizeDevice);
instanceHandel.Fields.Add(mapFunctions);

await Task.WhenAll(tasks);
logger.Timestamp("Sync enums and datatypes done.");
foreach (XmlNode node in commands)
{
    var proto = node.SelectSingleNode("proto[not(@api='vulkansc')]");
    if (proto is not null)
    {
        var functionName = proto.SelectSingleNode("name").InnerText;
        var returnType = proto.SelectSingleNode("type[not(@api='vulkansc')]").InnerText;

        Dictionary<string, int> paramNameIndex = new();
        List<ParamInfo> paramInfos = new();
        List<ParamInfo> reqParams = new();
        List<ParamInfo> optParams = new();

        int paramIndex = 0;
        foreach (XmlNode param in node.SelectNodes("param[not(@api='vulkansc')]"))
        { 
            var name = param.SelectSingleNode("name").InnerText;
            paramNameIndex.Add(name, paramIndex++);
            HandleParam(param, out var info);
            paramInfos.Add(info);
            if (info.IsOptional)
                optParams.Add(info);
            else
                reqParams.Add(info);
        }

        Function function = null;
        FunctionCall staticFunctionCall;
        if (functionName is not ("vkGetInstanceProcAddr" or "vkGetDeviceProcAddr" or "vkCreateInstance" or "vkEnumerateInstanceExtensionProperties" or "vkEnumerateInstanceLayerProperties" or "vkEnumerateInstanceVersion"))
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

            mapEvaluationFunctions.CodeScope.AddLogic(new CustomLogic($"{functionField.Name} = => {functionName}Evaluation"));
            Field evaluationReturnValue = null;
            if (function.ReturnType != PrimitiveBeefType.Void)
                evaluationReturnValue = new(VkLowerToBeefTranslation(functionName) + "EvaluationReturn", function.ReturnType) { InitialValue = new ConstValue("default", function.ReturnType), IsStatic = true };
            StaticFunction evaluationFunction = new(functionName + "Evaluation", function.ReturnType);
            evaluationFunction.Parameters.AddRange(function.Parameters);
            if(versionInfo.TryGetValue(functionName, out var version))
            {
                //if(version.BaseVulkanMinVersion is not null && (version?.ExtensionNames ?? []).Count == 0)
                if(version.Dependencies.Count > 0)
                    evaluationFunction.CodeScope.AddLogic(new CustomLogic($"Requires(Req{string.Join("", version.Dependencies.Select(d => "Version" + d.VulkanVersion.Replace(",", "").Replace(" ", "") + "Dependency" + string.Join("_", d.Extensions.Select(n => n.ToString()))))})"));
                //else
                //{
                //    foreach (var ext in version.ExtensionNames)
                //    {
                //        evaluationFunction.CodeScope.AddLogic(new CustomLogic($"RequiresExtension(.{version.BaseVulkanMinVersion ?? "null"}, .{version.ExtensionVulkanMinVersion ?? "null"}, \"{ext}\")"));
                //    }
                //}
            }
            foreach(var outParameter in evaluationFunction.Parameters.Select(p => p as RefArgument).Where(p => p is not null && p.RefrenceValue == RefType.Out))
            {
                if(outParameter.Type.Name.StartsWith('[') && outParameter.Type.Name.EndsWith(']'))
                {
                }
                else if(Handles.TryGetValue(outParameter.Type, out var handle))
                {
                    evaluationFunction.CodeScope.AddLogic(new Assign(outParameter, new ConstValue("(.)uint64.MaxValue", outParameter.Type)));
                }
                else
                {
                    evaluationFunction.CodeScope.AddLogic(new Assign(outParameter, new ConstValue("default", outParameter.Type)));
                }
            }

            var countCalledField = new Field(VkLowerToBeefTranslation(functionName) + "CallCount", PrimitiveBeefType.UInt32)
            {
                IsStatic = true,
            };
            evaluationFunction.CodeScope.AddLogic(new Assign(countCalledField, new ConstValue("1", PrimitiveBeefType.UInt32)) { AssignmentOperator = "+=" });
            EvaluationClass.Fields.Add(countCalledField);

            if (evaluationReturnValue is not null)
                evaluationFunction.CodeScope.AddLogic(new Return(evaluationReturnValue));
            //StaticFunctionCall evaluationCall = new StaticFunctionCall(null, evaluationFunction);
            //evaluationCall.PassGenericRange(functionDefinition.GenericArguments);
            //evaluationCall.PassArgumentRange(functionDefinition.Parameters);
            //mapEvaluationFunctions.CodeScope.AddLogic(new Assign(functionField, evaluationCall));
            if(evaluationReturnValue is not null)
                EvaluationClass.Fields.Add(evaluationReturnValue);
            EvaluationClass.Fields.Add(evaluationFunction);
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

        {
            var staticFunction = new StaticFunction(functionName, TypeTranslation[returnType])
            {
                Parameters = function.Parameters,
                GenericArguments = function.GenericArguments,
                CodeScope = Scope.Create(scope =>
                {
                    Variable variable = new("result", TypeTranslation[returnType]);

                    scope.Add(new Preprocessor("#if DEBUG_VULKAN_PRINT_HANDLES"));
                    foreach (var handle in function.Parameters.Where(t => Handles.ContainsKey(t.Type) && string.IsNullOrWhiteSpace(t.Type.PreName) 
                        && (t is not RefArgument refArg || refArg.RefrenceValue == RefType.None)))
                    {
                        if (handle.Type.Name == "*")
                            scope.Add(new CustomLogic($"Console.WriteLine(scope $\"{functionName}: {handle.Name} = 0x{{(uint64)*{handle.Name}:x}}\")"));
                        else
                            scope.Add(new CustomLogic($"Console.WriteLine(scope $\"{functionName}: {handle.Name} = 0x{{(uint64){handle.Name}:x}}\")"));
                        //if(handle.Type.Name == "*")
                        //    scope.Add(new CustomLogic($"Console.WriteLine((uint64)*{handle.Name})"));
                        //else
                        //    scope.Add(new CustomLogic($"Console.WriteLine((uint64){handle.Name})"));
                    }
                    scope.Add(new Preprocessor("#endif"));
                    if (returnType == "VkResult")
                    {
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
                    }
                    else if(returnType == "void")
                    {
                        scope.Add(staticFunctionCall);
                    }
                    else
                    {
                        scope.Add(new Return(staticFunctionCall));
                    }
                })

            };

            staticFunction.Add(Attrib.NoShow);
            VulkanDefinitionBlock.Lines.Add(staticFunction);

            function.Name += "External";
            function.Access = Access.Private;

            function = staticFunction;
        }

        string funcName = VkLowerToBeefTranslation(functionName);

        if (optParams.Count > 0 || true)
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

        var arrayOutputParameters = optParams.Where(p => p.LengthParameterName != "null-terminated" && p.LengthParameterName is not null).GroupBy(a => a.LengthParameterName);
        if (arrayOutputParameters.Count() == 1) {
            var onlyGroup = arrayOutputParameters.First();
            var countParam = function.Parameters.Find(p => p.Name == ParamTranslation(onlyGroup.Key));

            if(countParam is not null && countParam.Type.Underlying is not null)
            {
                var arrayParam = onlyGroup.Select(g => function.Parameters.First(p => p.Name == ParamTranslation(g.Name))).ToArray();
                var restParam = function.Parameters.Where(p => p != countParam && !arrayParam.Contains(p)).ToArray();

                var firstUnderlyingType = arrayParam.First().Type.Underlying.Name == "void" ? PrimitiveBeefType.UInt8 : arrayParam.First().Type.Underlying;

                Variable firstArray = new(arrayParam.First().Name, firstUnderlyingType.Array());
                Variable local = new(countParam.Name, countParam.Type.Underlying);
                StaticFunctionCall getArrayLengthInvoktion = new(Namespace, function)
                {
                    StartArguments = function.Parameters.Select<IParameter, IValue>(p =>
                    {
                        if (arrayParam.Contains(p))
                        {
                            return new ConstValue("null", p.Type);
                        }
                        else if (countParam == p)
                        {
                            return local.Refrence();
                        }
                        else
                        {
                            return new ConstValue(p.Name, p.Type);
                        }
                    }).ToArray(),
                    StartGenerics = function.GenericArguments.ToArray(),
                };
                StaticFunctionCall getArrayDataInvoktion = new(Namespace, function)
                {
                    StartArguments = function.Parameters.Select<IParameter, IValue>(p =>
                    {
                        if (arrayParam.Contains(p))
                        {
                            return ((Variable)p).AccessField("CArray()", p.Type);
                        }
                        else if (countParam == p)
                        {
                            return local.Refrence();
                        }
                        else
                        {
                            return new ConstValue(p.Name, p.Type);
                        }
                    }).ToArray(),
                    StartGenerics = function.GenericArguments.ToArray(),
                };

                StaticFunction staticFunction = new(funcName.Replace(function.Parameters[0].Type.Name, ""), new BType("mixin", null))
                {
                    GenericArguments = new(function.GenericArguments),
                };
                staticFunction.CodeScope.AddLogic(DeclareLocal.Zero(local));
                staticFunction.CodeScope.AddLogic(getArrayLengthInvoktion);
                staticFunction.CodeScope.AddLogic(new DeclareLocal(firstArray, new AllocateArray("scope:mixin", local)));
                foreach (var array in arrayParam.Skip(1))
                {
                    var underlyingType = array.Type.Underlying == PrimitiveBeefType.Void ? PrimitiveBeefType.UInt8 : array.Type.Underlying;
                    Variable outParameter = new(array.Name, underlyingType.Array().Out());
                    staticFunction.Parameters.Add(outParameter);
                    staticFunction.CodeScope.AddLogic(new Assign(outParameter, new AllocateArray("scope:mixin", local)));
                }
                staticFunction.CodeScope.AddLogic(getArrayDataInvoktion);
                staticFunction.CodeScope.AddLogic(new MixinReturn(firstArray));

                staticFunction.Parameters.AddRange(restParam);
                VulkanDefinitionBlock.Lines.Add(staticFunction);
            }
        }


        void TryCreateConstArrayFunc(IFunction function, Dictionary<string, int> paramNameToIndex)
        {
            Dictionary<int, int> arrayLinkedValues = new();

            foreach (XmlNode param in node.SelectNodes("./param[@len and not(@api='vulkansc')]"))
            {
                if (paramNameToIndex.TryGetValue(param.Attributes["len"].Value, out var lenParamIndex))
                {
                    int paramIndex = paramNameToIndex[param.SelectSingleNode("name").InnerText];
                    if (paramInfos[lenParamIndex].Type.Name != "*" && paramInfos[paramIndex].BaseType != PrimitiveBeefType.Void // Count value is not pointer
                        && paramInfos[lenParamIndex].RefType == RefType.None) // and must not be a ref type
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

                var arrayOutputParameters = optParams.Where(p => p.LengthParameterName != "null-terminated" && p.LengthParameterName is not null).GroupBy(a => a.LengthParameterName);
                if (arrayOutputParameters.Count() == 1)
                {
                    var onlyGroup = arrayOutputParameters.First();
                    var countParam = function.Parameters.Find(p => p.Name == ParamTranslation(onlyGroup.Key));

                    if (countParam is not null && countParam.Type.Underlying is not null)
                    {
                        var arrayParam = onlyGroup.Select(g => function.Parameters.First(p => p.Name == ParamTranslation(g.Name))).ToArray();
                        var restParam = function.Parameters.Skip(1).Where(p => p != countParam && !arrayParam.Contains(p)).ToArray();

                        var firstUnderlyingType = arrayParam.First().Type.Underlying.Name == "void" ? PrimitiveBeefType.UInt8 : arrayParam.First().Type.Underlying;
                        Variable firstArray = new(arrayParam.First().Name, firstUnderlyingType.Array());
                        Variable local = new(countParam.Name, countParam.Type.Underlying);
                        StaticFunctionCall getArrayLengthInvoktion = new(Namespace, function)
                        {
                            StartArguments = function.Parameters.Select<IParameter, IValue>(p =>
                            {
                                if (arrayParam.Contains(p))
                                {
                                    return new ConstValue("null", p.Type);
                                }
                                else if (countParam == p)
                                {
                                    return local.Refrence();
                                }
                                else if(restParam.Contains(p))
                                {
                                    return new ConstValue(p.Name, p.Type);
                                }
                                else
                                {
                                    return new ConstValue("this", p.Type);
                                }
                            }).ToArray(),
                            StartGenerics = function.GenericArguments.ToArray(),
                        };
                        StaticFunctionCall getArrayDataInvoktion = new(Namespace, function)
                        {
                            StartArguments = function.Parameters.Select<IParameter, IValue>(p =>
                            {
                                if (arrayParam.Contains(p))
                                {
                                    return ((Variable)p).AccessField("CArray()", p.Type);
                                }
                                else if (countParam == p)
                                {
                                    return local.Refrence();
                                }
                                else if (restParam.Contains(p))
                                {
                                    return new ConstValue(p.Name, p.Type);
                                }
                                else
                                {
                                    return new ConstValue("this", p.Type);
                                }
                            }).ToArray(),
                            StartGenerics = function.GenericArguments.ToArray(),
                        };


                        MemberFunction memberFunction = new(funcName.Replace(function.Parameters[0].Type.Name, ""), new BType("mixin", null))
                        {
                            GenericArguments = new(function.GenericArguments),
                        };
                        memberFunction.CodeScope.AddLogic(DeclareLocal.Zero(local));
                        memberFunction.CodeScope.AddLogic(getArrayLengthInvoktion);
                        memberFunction.CodeScope.AddLogic(new DeclareLocal(firstArray, new AllocateArray("scope:mixin", local)));
                        foreach (var array in arrayParam.Skip(1))
                        {
                            var underlyingType = array.Type.Underlying.Name == "void" ? PrimitiveBeefType.UInt8 : array.Type.Underlying;
                            Variable outParameter = new(array.Name, underlyingType.Array().Out());
                            memberFunction.Parameters.Add(outParameter);
                            memberFunction.CodeScope.AddLogic(new Assign(outParameter, new AllocateArray("scope:mixin", local)));
                        }
                        memberFunction.CodeScope.AddLogic(getArrayDataInvoktion);
                        memberFunction.CodeScope.AddLogic(new MixinReturn(firstArray));

                        memberFunction.Parameters.AddRange(restParam);
                        handle.Fields.Add(memberFunction);
                    }
                }
                //if ((funcName.StartsWith("Get") || funcName.StartsWith("Enumerate")) && function.Parameters.Count == 3 && function.Parameters[1].Type.Underlying is not null && function.Parameters[1].Type.Underlying.Name.StartsWith("uint") && function.Parameters[2].Type.Name == "*")
                //{
                //    {
                //        Variable listArgument = new("list", new BType("System.Collections.List", null).Generic(function.Parameters[2].Type.Underlying));
                //        Variable local = new("count", function.Parameters[1].Type.Underlying);
                //        StaticFunctionCall getArrayLengthInvoktion = new(Namespace, function)
                //        {
                //            StartArguments = new[]
                //            {
                //        (IValue)new ConstValue("this", function.Parameters[0].Type),
                //        local.Refrence(),
                //        new ConstValue("null", function.Parameters[2].Type),
                //        },
                //            StartGenerics = function.GenericArguments.ToArray(),
                //        };
                //        StaticFunctionCall getArrayDataInvoktion = new(Namespace, function)
                //        {
                //            StartArguments = new[]
                //            {
                //        (IValue)new ConstValue("this", function.Parameters[0].Type),
                //        local.Refrence(),
                //        listArgument.AccessField("Ptr", function.Parameters[2].Type),
                //        },
                //            StartGenerics = function.GenericArguments.ToArray(),
                //        };
                        //MemberFunction memberFunction = new(funcName.Replace(function.Parameters[0].Type.Name, ""), function.ReturnType)
                        //{
                        //    GenericArguments = new(function.GenericArguments),
                        //    Parameters = new()
                        //    {
                        //        listArgument
                        //    },
                        //};

                        //memberFunction.CodeScope.AddLogic(DeclareLocal.Uninitialized(local));
                        //memberFunction.CodeScope.AddLogic(getArrayLengthInvoktion);
                        //memberFunction.CodeScope.AddLogic(new Assign(listArgument.AccessField("Count", PrimitiveBeefType.Int64), local));
                        //if (memberFunction.ReturnType == PrimitiveBeefType.Void)
                        //    memberFunction.CodeScope.AddLogic(getArrayDataInvoktion);
                        //else
                        //    memberFunction.CodeScope.AddLogic(new Return(getArrayDataInvoktion));
                        //handle.Fields.Add(memberFunction);
                //    }
                //    {
                //        Variable array = new("array", function.Parameters[2].Type.Underlying.Array());
                //        Variable local = new("count", function.Parameters[1].Type.Underlying);
                //        StaticFunctionCall getArrayLengthInvoktion = new(Namespace, function)
                //        {
                //            StartArguments = new[]
                //            {
                //        (IValue)new ConstValue("this", function.Parameters[0].Type),
                //        local.Refrence(),
                //        new ConstValue("null", function.Parameters[2].Type),
                //        },
                //            StartGenerics = function.GenericArguments.ToArray(),
                //        };
                //        StaticFunctionCall getArrayDataInvoktion = new(Namespace, function)
                //        {
                //            StartArguments = new[]
                //            {
                //        (IValue)new ConstValue("this", function.Parameters[0].Type),
                //        local.Refrence(),
                //        array.AccessField("CArray()", function.Parameters[2].Type),
                //        },
                //            StartGenerics = function.GenericArguments.ToArray(),
                //        };
                //        MemberFunction memberFunction = new(funcName.Replace(function.Parameters[0].Type.Name, ""), new BType("mixin", null))
                //        {
                //            GenericArguments = new(function.GenericArguments),
                //        };

                //        memberFunction.CodeScope.AddLogic(DeclareLocal.Uninitialized(local));
                //        memberFunction.CodeScope.AddLogic(getArrayLengthInvoktion);
                //        memberFunction.CodeScope.AddLogic(new DeclareLocal(array,  new AllocateArray("scope:mixin", local)));
                //        memberFunction.CodeScope.AddLogic(getArrayDataInvoktion);
                //        memberFunction.CodeScope.AddLogic(new MixinReturn(array));
                //        handle.Fields.Add(memberFunction);
                //    }
                //}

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
    string vkStructExtends = attribs["structextends"]?.Value;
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

    if(vkStructExtends is not null)
    {
        foreach(var extend in vkStructExtends.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if(!structExtends.TryGetValue(extend, out var list))
            {
                list = new();
                structExtends.Add(extend, list);
            }
            list.Add(dataType);
        }
    }

    return dataType;
}

void InitializeDataType(XmlNode node, DataDefinition dataType, BType beefType)
{
    var memberNodes = node.SelectNodes("member[not(@api='vulkansc')]");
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

        Field mem;
        if (memberInfos[memberIndex].Name == "pNext")
        {
            var extDataType = new DataDefinition("Extension", dataType);
            extDataType.Fields.Add(new Field("PNext", PrimitiveBeefType.VoidPtr));
            extDataType.Access = Access.Public;
            extensionStruct.Add(dataType, extDataType);
            dataType.Definitions.Add(extDataType);
            mem = new Field("Extension", extDataType.GetBeefType());
        }
        else if (memberInfos[memberIndex].Name == "ppEnabledExtensionNames" && dataType.Name == "InstanceCreateInfo")
        {
            mem = new Field(FieldNameTranslation(memberInfos[memberIndex].Name), InstanceExtensionsClass.GetBeefType().Ptr());
        }
        else if (memberInfos[memberIndex].Name == "ppEnabledExtensionNames" && dataType.Name == "DeviceCreateInfo")
        {
            mem = new Field(FieldNameTranslation(memberInfos[memberIndex].Name), DeviceExtensionsClass.GetBeefType().Ptr());
        }
        else if (memberInfos[memberIndex].Name == "ppEnabledLayerNames" && dataType.Name == "InstanceCreateInfo")
        {
            mem = new Field(FieldNameTranslation(memberInfos[memberIndex].Name), InstanceLayerClass.GetBeefType().Ptr());
        }
        else
        {
            mem = new Field(FieldNameTranslation(memberInfos[memberIndex].Name), memberInfos[memberIndex].Type);
        }
        members[memberIndex] = mem;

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

    foreach (XmlNode member in node.SelectNodes("./member[@len and not(@api='vulkansc')]"))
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
        if (kvp.Value.Count == 1 && kvp.Value[0] is int fieldIndex && members[fieldIndex].Type.Name == "*")
        {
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
            if(!createInfoFunctions.TryAdd(beefType, createFunc))
                Console.WriteLine($"Failed to add {beefType} create info function because a function was already added.");
        }
    }

    if(dataType.Name.Contains("Limit") || dataType.Name.Contains("Features") || dataType.Name.Contains("Properties"))
    {
        //DataDefinition compareStruct = new(dataType.Name + "Compare", dataType.Context);
        DataDefinition compareStruct = new("Compare", dataType);
        BType featureCompare = new BType("FeatureCompare", null);

        StaticFunction equalOperator = new("operator ==", PrimitiveBeefType.Bool32)
        {
            Attrib.Commutable,
            Attrib.Inline
        };
        equalOperator.Parameters.Add(new Variable("from", PrimitiveBeefType.Self));
        equalOperator.Parameters.Add(new Variable("to", dataType.GetBeefType()));
        // if(!from.ShaderBufferInt64Atomics.Compare(to.ShaderBufferInt64Atomics)) return false;

        foreach (var field in dataType.Fields.Where(f => f is Field && f.Name != "SType" && f.Name != "PNext"))
        {
            equalOperator.CodeScope.AddLogic(new CustomLogic($"if(!from.{field.Name}.Compare(to.{field.Name})) return false"));
            var compField = new Field(field.Name, featureCompare.Generic(field.Type));
            compareStruct.Fields.Add(compField);
        }
        equalOperator.CodeScope.AddLogic(new CustomLogic("return true"));
        compareStruct.Fields.Add(equalOperator);
        dataType.Definitions.Add(compareStruct);
    }
}

void AddExtensions(XmlNode node, DataDefinition dataType, BType beefType)
{
    if (structExtends.TryGetValue(node.Attributes["name"]?.Value, out var extendedList))
    {
        DataDefinition extensionType = extensionStruct[dataType];
        foreach (var extendedType in extendedList)
        {

            var extName = extendedType.Name.Replace("CreateInfo", "").RemoveFromStart("Device").RemoveFromStart("Instance").RemoveFromStart("PhysicalDevice");
            if (dataType.Fields.Any(f => f.Name == extName))
                extName = extendedType.Name;
            extName = char.IsNumber(extName[0]) ? "_" + extName : extName;
            Property extensionFieldPtr = new("Extension" + extName, extendedType.GetBeefType().Ptr());
            extensionFieldPtr.Access = Access.Private;
            var structType = extendedType.Fields.Select(f => f as Field).First(f => f is not null && f.Name == "SType");
            extensionFieldPtr.Set = new Scope()
            {
                new CustomLogic("value.Extension.PNext = PNext"),
                new CustomLogic("PNext = value"),
            };

            if(structType.InitialValue is ConstValue sTypeValue)
            {
                extensionFieldPtr.Get = new Scope()
                {
                    new CustomLogic($"{extensionFieldPtr.Type} next = ({extensionFieldPtr.Type})PNext"),
                    new Scope()
                    {
                        Prescope = "while(next != null) ",
                        Lines = new()
                        {
                            new CustomLogic($"if(next.SType == {sTypeValue.Value}) return (.)next"),
                            new CustomLogic($"next = ({extensionFieldPtr.Type})next.Extension.PNext")
                        }
                    },
                    new CustomLogic("return next"),
                };
            }
            extensionType.Fields.Add(extensionFieldPtr);

            if (!extendedType.Fields.Any(f => f.Name == "SType" && f is Field field && field.InitialValue is null))
            {
                var validExtendedMemberFields = extendedType.Fields.Where(f => f.Name != "SType" && f.Name != "PNext" && f is Field);
                if (validExtendedMemberFields.Count() == 1)
                {
                    var field = validExtendedMemberFields.First();
                    var fieldName = field.Name.RemoveFromStart("Device").RemoveFromStart("Instance").RemoveFromStart("PhysicalDevice");
                    fieldName = char.IsNumber(fieldName[0]) ? "_" + fieldName : fieldName;

                    //if (field.Type == PrimitiveBeefType.Bool32 && !fieldName.Contains("Enable"))
                    //    fieldName = "Enable" + fieldName;

                    if (extensionType.Fields.Any(f => f.Name == fieldName))
                        fieldName = extName;
                    Property extensionFieldSingle = new(fieldName, field.Type);
                    extensionFieldSingle.Set = new Scope()
                {
                    new CustomLogic($"var ptr = VulkanParameterAllocator.TempAlloc({extendedType.GetBeefType()}.Create({field.Name}: value))"),
                    new CustomLogic($"Extension{extName} = ptr"),
                };
                    extensionType.Fields.Add(extensionFieldSingle);
                }
                else
                {
                    Property extensionField = new(extName, extendedType.GetBeefType().Ref());
                    extensionField.Set = new Scope()
                {
                    new CustomLogic("var ptr = VulkanParameterAllocator.TempAlloc(value)"),
                    new CustomLogic($"Extension{extName} = ptr"),
                };
                    extensionField.GetMut = true;

                    if (structType.InitialValue is ConstValue sTypeValue2)
                    {
                        extensionField.Get = new Scope()
                    {
                        new CustomLogic($"{extensionFieldPtr.Type} next = ({extensionFieldPtr.Type})PNext"),
                        new Scope()
                        {
                            Prescope = "while(next != null) ",
                            Lines = new()
                            {
                                new CustomLogic($"if(next.SType == {sTypeValue2.Value}) return ref *(.)next"),
                                new CustomLogic($"next = ({extensionFieldPtr.Type})next.Extension.PNext")
                            }
                        },
                        new CustomLogic($"next = VulkanParameterAllocator.TempAlloc(default({extendedType.GetBeefType()}))"),
                        new CustomLogic($"next.SType = {(structType.InitialValue as ConstValue).Value}"),
                        new CustomLogic($"next.Extension.PNext = PNext"),
                        new CustomLogic($"PNext = next"),
                        new CustomLogic($"return ref *next"),
                    };
                    }
                    extensionType.Fields.Add(extensionField);
                }
            }
        }
    }
}

void HandleParam(XmlNode param, out ParamInfo info)
{
    var arrayRef = RefType.None;
    var itemRef = RefType.None;
    var nameNode = param.SelectSingleNode("name");
    var typeNode = param.SelectSingleNode("type[not(@api='vulkansc')]");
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

    var name = nameNode.InnerText;
    if (name == "params")
        name = "Params";

    info = new(name, beefDataType, beefPointerType, arrayRef, itemRef, param.Attributes["optional"]?.Value == "true");
    info.LengthParameterName = param.Attributes["len"]?.Value; 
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
    var typeNode = param.SelectSingleNode("type[not(@api='vulkansc')]");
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

    public static string RemoveFromStart(this string str, string toRemove)
    {
        if (str.StartsWith(toRemove))
            return str.Substring(toRemove.Length);
        return str;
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

class ProgramData
{
    public static Dictionary<string, int> ExtensionNumber = new(); 
    public static Dictionary<int, string> ExtensionName = new(); 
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
record ParamInfo(string Name, BType BaseType, BType Type, RefType ArrayRef, RefType RefType, bool IsOptional)
{
    public string LengthParameterName;
}

public record VersionExpression
{
    public List<(string VulkanVersion, int[] Extensions)> Dependencies = new();

    public void AddOption(string vulkanVersion, string expression)
    {
        var enumerator = expression.GetEnumerator();
        var variants = Parse(enumerator);
        foreach(var variant in variants)
        {
            Dependencies.Add((variant.SingleOrDefault(v => v.StartsWith("VK_API_VERSION_")) is string inlineVersion ? inlineVersion["VK_API_VERSION_".Length..].Replace('_', ',') : vulkanVersion, variant.Where(v => ExtensionNumber.ContainsKey(v)).Select(s => ExtensionNumber[s]).ToArray()));
        }
    }

    List<List<string>> Parse(IEnumerator<char> expression)
    {
        List<List<string>> options = new();
        List<List<string>> currentUsage = new();
        currentUsage.Add(new());
        StringBuilder sb = new();
        while(expression.MoveNext())
        {
            var c = expression.Current;

            if(c == '+')
            {
                foreach(var usage in currentUsage)
                    usage.Add(sb.ToString());
                sb.Clear();
            }
            else if(c == ' ')
            {
            }
            else if(c == ',')
            {
                foreach (var usage in currentUsage)
                    usage.Add(sb.ToString());
                options.AddRange(currentUsage);
                currentUsage = new();
                sb.Clear();
            }
            else if(c == '(')
            {
                List<List<string>> newUsage = [];
                List<List<string>> oldUsage = currentUsage;
                foreach(var oldUsageList in oldUsage)
                {
                    foreach(var newUsageList in Parse(expression))
                    {
                        newUsage.Add([..oldUsageList, ..newUsageList]);
                    }
                }
                currentUsage = newUsage;
            }
            else if(c == ')')
            {
                break;
            }
            else
            {
                sb.Append(c);
            }
        }
        foreach (var usage in currentUsage)
            usage.Add(sb.ToString());
        options.AddRange(currentUsage);
        return options;
    }

    enum State
    {
        Eval,
        Ext,
    }
}
