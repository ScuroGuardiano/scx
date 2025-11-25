using System.Runtime.InteropServices;

namespace Scx.Net.Core;

[StructLayout(LayoutKind.Sequential)]
public struct DispatchedTask
{
    public int Pid { get; set; }
    public int Cpu { get; set; }
    public ulong Flags { get; set; }
    public ulong SliceNs { get; set; }
    public ulong VTime { get; set; }
    public ulong EnqCnt { get; set; }
}
