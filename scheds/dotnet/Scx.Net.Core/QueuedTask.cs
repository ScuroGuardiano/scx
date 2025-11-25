using System.Runtime.InteropServices;

namespace Scx.Net.Core;

[StructLayout(LayoutKind.Sequential)]
public struct QueuedTask
{
    public int Pid { get; set; }
    public int Cpu { get; set; }
    public ulong NrCpusAllowed { get; set; }
    public ulong Flags { get; set; }
    public ulong StartTs { get; set; }
    public ulong StopTs { get; set; }
    public ulong ExecRuntime { get; set; }
    public ulong Weight { get; set; }
    public ulong VTime { get; set; }
    public ulong EnqCnt { get; set; }
}
