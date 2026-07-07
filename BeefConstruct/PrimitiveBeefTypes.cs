using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeefConstruct
{
    public class PrimitiveBeefType
    {
        public static Dictionary<string, BType> Translation;

        public static BType Implicit = new("implicit", null);
        public static BType Void = new("void", null);
        public static BType VoidPtr = Void.Ptr();

        public static BType Float = new("float", null);
        public static BType Double = new("double", null);

        public static BType Bool32 = new("Bool32", null);
        public static BType Char8 = new("char8", null);

        public static BType UInt64 = new("uint64", null);
        public static BType UInt32 = new("uint32", null);
        public static BType UInt16 = new("uint16", null);
        public static BType UInt8 = new("uint8", null);

        public static BType Int64 = new("int64", null);
        public static BType Int32 = new("int32", null);
        public static BType Int16 = new("int16", null);
        public static BType Int8 = new("int8", null);

        public static BType String = new("String", null);
        public static BType StringView = new("StringView", null);

        public static BType Self = new("Self", null);
        public static BType RequiredDependency = new("RequiredDependency", null);


        static PrimitiveBeefType()
        {
            Translation = new()
            {
                ["void"] = Void,

                ["char"] = Char8,

                ["float"] = Float,
                ["double"] = Double,

                ["size_t"] = UInt64,
                ["uint64_t"] = UInt64,
                ["uint32_t"] = UInt32,
                ["uint16_t"] = UInt16,
                ["uint8_t"] = UInt8,
                ["int64_t"] = Int64,
                ["int32_t"] = Int32,
                ["int16_t"] = Int16,
                ["int8_t"] = Int8,

                ["HWND"] = new("uint64", null),
                ["HINSTANCE"] = new("uint64", null),
                ["HANDLE"] = new("uint64", null),

                ["VkSampleMask"] = UInt32,
                ["VkBool32"] = Bool32,
                ["VkFlags"] = UInt32,
                ["VkFlags64"] = UInt64,
                ["VkDeviceSize"] = UInt64,
                ["VkDeviceAddress"] = UInt64,

                ["PFN_vkVoidFunction"] = VoidPtr,
                ["PFN_vkDebugUtilsMessengerCallbackEXT"] = VoidPtr,
            };
        }
    }
}
