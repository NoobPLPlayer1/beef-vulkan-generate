using BeefConstruct;
using System.Text;
using static VulkanBindingExtension;

StringBuilder sb = new();



Console.WriteLine(sb.ToString());

//class InstanceBuilder
//{
//    public string InstanceName;
//    public List<string> Extensions = new();
//    public List<string> Layers = new();

//    public int VulkanVersion;
//    public int ApplicationVersion;
//    public int EngineVersion;

//    public string ApplicationName;

//    public void WriteData(StringBuilder sb)
//    {
//        sb.Indent().Write($"public Vulkan.Instance {InstanceName} ~ _.Destroy()").EndLine();
//    }
//    public void WriteInitialize(StringBuilder sb)
//    {
//        sb.Indent().Write("Vulkan.CreateInstance").Begin();
//        foreach (var item in sb.Next().Write("scope char8*[]").OverArguments(Extensions))
//            sb.Append('"').Write(item).Append('"');
//        foreach (var item in sb.Next().Write("scope char8*[]").OverArguments(Layers))
//            sb.Append('"').Write(item).Append('"');
//        sb.End().EndLine();
//    }
//}


class VulkanMemoryBuilder
{
    BType VulkanBuffer = new("Vulkan.Buffer", null);

    public List<Field> VertexBuffers = new();
    public List<Field> UniformBuffers = new();
    public List<Field> StorageBuffers = new();

    public List<Field> SingleUniformBuffers = new();
    public List<Field> SingleStorageBuffers = new();

    public List<Field> AllBuffers = new();

    public Field FrameSize = new("FrameCount", PrimitiveBeefType.UInt32);
    public Field Device = new("Device", new BType("Vulkan.Device", null));
    public MemberFunction DeviceDestroy = new("Destroy", PrimitiveBeefType.Void);

    public void AddVertexBuffer(string name)
    {
        Field field = new(name, VulkanBuffer.Array())
        {
            InitialValue = FrameSize,
            Destructor = new MemberFunctionCall(Device, DeviceDestroy),
        };
        VertexBuffers.Add(field);
        AllBuffers.Add(field);
    }

    public void AddUniformBuffer(string name)
    {
        Field field = new(name, VulkanBuffer.Array())
        {
            InitialValue = FrameSize,
            Destructor = new MemberFunctionCall(Device, DeviceDestroy),
        };
        VertexBuffers.Add(field);
        AllBuffers.Add(field);
    }

    public void AddStorageBuffer(string name)
    {
        Field field = new(name, VulkanBuffer.Array())
        {
            InitialValue = FrameSize,
            Destructor = new MemberFunctionCall(Device, DeviceDestroy),
        };
        VertexBuffers.Add(field);
        AllBuffers.Add(field);
    }

    public void AddSingleUniformBuffer(string name)
    {
        Field field = new(name, VulkanBuffer)
        {
            InitialValue = FrameSize,
            Destructor = new MemberFunctionCall(Device, DeviceDestroy),
        };
        VertexBuffers.Add(field);
        AllBuffers.Add(field);
    }

    public void AddSingleStorageBuffer(string name)
    {
        Field field = new(name, VulkanBuffer);
        VertexBuffers.Add(field);
        AllBuffers.Add(field);
    }

    public void Build(string name, IContext context)
    {
        DataDefinition result = new(name, context);

        result.Fields.AddRange(AllBuffers);
        var bufferSizes = AllBuffers.Select(b => new Variable($"{b.Name}Size", PrimitiveBeefType.UInt64));

        

        MemberFunction function = new("Initialize", PrimitiveBeefType.Void);
        result.Fields.Add(function);

        Variable memorySize = new("memorySize", PrimitiveBeefType.UInt64);
        function.CodeScope.AddLogic(new Assign(memorySize, new OperatorSeries("*", FrameSize, new OperatorSeries("*", bufferSizes.ToArray()))));
    }
}