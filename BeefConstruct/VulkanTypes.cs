using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BeefConstruct;

namespace BeefConstruct
{
    public record VkEnumGroup(string Name)
    {
        public List<VkEnumValue> EnumValues = new();
    }

    public record VkEnumValue(string Name, int Value)
    {
        public List<string> Alias = new();
        public string? Extension;
    }

    public record VkDataType(string Name)
    {
        public List<VkMember> EnumValues = new();
    }

    public record VkMember(string Name)
    {
        public List<VkMember> EnumValues = new();
    }

    public record VkCommand(string Name)
    {
        public List<VkMember> EnumValues = new();
    }

    public record VkParam(string Name)
    {
        public int Pointer { get; set; }
        public int Array { get; set; }
        public RefType RefType { get; set; }
    }
}
