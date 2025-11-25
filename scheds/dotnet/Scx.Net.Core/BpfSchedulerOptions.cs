namespace Scx.Net.Core;

public sealed class BpfSchedulerOptions
{
    public bool Partial { get; set; }
    public bool Debug { get; set; }
    public bool BuiltinIdle { get; set; }
    public ulong DefaultSliceNs { get; set; }
    public required string SchedulerName { get; set; }
}
