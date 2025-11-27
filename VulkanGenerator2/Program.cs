using System;
using System.Xml.Serialization;
using System.Collections.Generic;
using System.Net;
using System.Xml;
using BeefConstruct;
using System.Text;
using VulkanType = BeefConstruct.Type;
using VulkanEnum = BeefConstruct.Enum;
using System.Diagnostics;

Action<string> Log = Console.WriteLine;
Stopwatch sw = new();
sw.Start();
WebRequest req = WebRequest.Create("https://raw.githubusercontent.com/KhronosGroup/Vulkan-Docs/main/xml/vk.xml");
Stream stream = req.GetResponse().GetResponseStream();
sw.Stop();
Log($"Web request: {sw.ElapsedMilliseconds}ms");
sw.Restart();

XmlSerializer serializer = new(typeof(Registry));
Registry registry = (Registry)serializer.Deserialize(stream);
sw.Stop();
Log($"Deserialize: {sw.ElapsedMilliseconds}ms");
sw.Restart();

VulkanBindingExtension.PrimitiveTypeMapping = new()
{
    ["int8_t"] = "int8",
    ["uint8_t"] = "uint8",
    ["int16_t"] = "int16",
    ["uint16_t"] = "uint16",
    ["int32_t"] = "int32",
    ["uint32_t"] = "uint32",
    ["int64_t"] = "int64",
    ["uint64_t"] = "uint64",
    ["size_t"] = "uint64",

    ["float"] = "float",
    ["double"] = "double",
    ["void"] = "void",
    ["char"] = "char8",
};

VulkanBindingExtension.BannedWords = new()
{
    "vk",
    "Vk",
};

foreach (var ext in registry.Tags.Tag)
{
    VulkanBindingExtension.BannedWords.Add(ext.Name);
    VulkanBindingExtension.BannedWords.Add(ext.Name[0] + ext.Name.Substring(1).ToLower());
}

{
    StringBuilder temp = new();
    foreach (var type in registry.Types.Type)
    {
        if (type.Category == "bitmask" && type.Requires is not null)
        {
            VulkanBindingExtension.PrimitiveTypeMapping[type.Name] = temp.WriteVkLowerAsBeef(type.Requires).ToString();
            temp.Clear();
        }
    }
}

foreach (var feature in registry.Feature)
{
    foreach (var require in feature.Require)
    {
        foreach (var command in require.Command)
        {
            VulkanBindingExtension.NamespaceMapping[command.Name] = "";
        }
        foreach (var command in require.Type)
        {
            VulkanBindingExtension.NamespaceMapping[command._Name] = "";
        }
        foreach (var command in require.Enum)
        {
            VulkanBindingExtension.NamespaceMapping[command.Name] = "";
        }
    }
}
foreach (var extension in registry.Extensions.Extension)
{
    foreach (var require in extension.Require)
    {
        foreach (var command in require.Command)
        {
            VulkanBindingExtension.NamespaceMapping[command.Name] = extension.Author;
        }
        foreach (var command in require.Type)
        {
            VulkanBindingExtension.NamespaceMapping[command._Name] = extension.Author;
        }
        foreach (var command in require.Enum)
        {
            VulkanBindingExtension.NamespaceMapping[command.Name] = extension.Author;
        }
    }
}

Dictionary<string, (List<Command> Commands, List<VulkanEnum> Enums, List<VulkanType> Types)> bindings = new();
foreach(var tag in registry.Tags.Tag)
{
    bindings[tag.Name] = (new(), new(), new());
}

StringBuilder sb = new();
sb.Append("namespace Vulkan").Open();
{
    sb.Indent().Write("public static").Open();
    foreach (var command in registry.Commands.Command)
    {
        if (command.Alias is not null)
            continue;

        sb.Indent().WriteLinkAttribute(command).NextLine();
        sb.Indent().WriteCommand(command, "public static").EndLine();

        if (command.Proto.Name.StartsWith("vkGet") || command.Proto.Name.StartsWith("vkCreate") || command.Proto.Name.StartsWith("vkEnumerate"))
        {
            WriteOutCommand(sb, command);
        }
    }
    sb.Close();
}
{
    foreach (var type in registry.Types.Type)
    {
        if (type.Alias is not null || type.Category != "struct")
            continue;
        sb.Indent().Write("struct").Next().WriteVkLowerAsBeef(type._Name).Open();

        foreach (var member in type.Member)
        {
            sb.Indent().WriteMember(member, "public").EndLine();
        }

        sb.Close();
    }
}
{
    foreach (var type in registry.Enums)
    {
        sb.Indent().Write("enum").Next().WriteVkLowerAsBeef(type.Name).Open();

        if(type.Type == "bitmask")
            foreach (var member in type.Enum)
            {
                sb.Indent().Write("case").Next().WriteVkUpperAsBeef(member.Name).Next().Write(member.Bitpos).WriteEquals(" << 1").EndLine();
            }
        else
            foreach (var member in type.Enum)
            {
                sb.Indent().Write("case").Next().WriteVkUpperAsBeef(member.Name).WriteEquals(member.Value).EndLine();
            }

        sb.Close();
    }
}
sb.Close();
sw.Stop();
Log($"Create binding: {sw.ElapsedMilliseconds}ms");
sw.Restart();

File.WriteAllText("sample.txt", sb.ToString()); 
sw.Stop();
Log($"Write binding: {sw.ElapsedMilliseconds}ms");
var process = Process.Start("notepad.exe", "sample.txt");
Console.ReadKey();
process.CloseMainWindow();


static void WriteOutCommand(StringBuilder sb, Command command)
{
}