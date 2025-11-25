using System.Runtime.InteropServices;

namespace Scx.Net.Core.Impl;

public sealed class RustcoreBpfScheduler : IBpfScheduler
{
    private nuint _nativeSchedPtr = 0;
    public const int RlCpuAny = 1 << 20;

    public ulong GetCpusOnline()
    {
        return NativeBridge.GetNrOnlineCpus(_nativeSchedPtr);
    }
    
    public ulong CpusOnline => NativeBridge.GetNrOnlineCpus(_nativeSchedPtr);
    public ulong RunningCount => NativeBridge.GetNrRunning(_nativeSchedPtr);
    public ulong QueuedCount => NativeBridge.GetNrQueued(_nativeSchedPtr);
    public ulong UserDispatchesCount => NativeBridge.GetUserDispatchesCount(_nativeSchedPtr);
    public ulong KernelDispatchesCount => NativeBridge.GetKernelDispatchesCount(_nativeSchedPtr);
    public ulong CancelDispatchesCount => NativeBridge.GetCancelDispatchesCount(_nativeSchedPtr);
    public ulong BounceDispatchesCount => NativeBridge.GetBounceDispatchesCount(_nativeSchedPtr);
    public ulong FailedDispatchesCount => NativeBridge.GetFailedDispatchesCount(_nativeSchedPtr);
    public ulong SchedulerCongestedCount => NativeBridge.GetSchedulerCongestedCount(_nativeSchedPtr);
    public bool Exited => NativeBridge.Exited(_nativeSchedPtr) == 1;
    
    public int Init(Action<BpfSchedulerOptions> configure)
    {
        _nativeSchedPtr = NativeBridge.Init();
        return 0;
    }

    public void NotifyComplete(ulong pendingCount)
    {
        NativeBridge.NotifyComplete(_nativeSchedPtr, pendingCount);
    }

    public int SelectCpu(int pid, int cpu, ulong flags)
    {
        return NativeBridge.SelectCpu(_nativeSchedPtr, pid, cpu, flags);
    }

    public unsafe int TryDequeueTask(out QueuedTask task)
    {
        var tmpTask = new QueuedTask();
        var res = NativeBridge.DequeueTask(_nativeSchedPtr, &tmpTask);

        task = tmpTask;
        
        return res;
    }

    public unsafe int DispatchTask(ref readonly DispatchedTask task)
    {
        fixed (DispatchedTask* pTask = &task)
        {
            return NativeBridge.DispatchTask(_nativeSchedPtr, pTask);
        }
    }

    public int ShutdownAndReport()
    {
        NativeBridge.Shutdown(_nativeSchedPtr);
        return 1;
    }
    
    public void Dispose()
    {
        if (_nativeSchedPtr != 0)
        {
            NativeBridge.Free(_nativeSchedPtr);
            _nativeSchedPtr = 0;
        }
    }
}

internal static partial class NativeBridge
{
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "init_bpf_schedular")]
    public static partial nuint Init();

    [LibraryImport("scx_rlcore_bridge", EntryPoint = "dequeue_task")]
    public static unsafe partial int DequeueTask(nuint scheduler, QueuedTask* task);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "dispatch_task")]
    public static unsafe partial int DispatchTask(nuint scheduler, DispatchedTask* task);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_nr_queued")]
    public static partial ulong GetNrQueued(nuint scheduler);

    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_nr_running")]
    public static partial ulong GetNrRunning(nuint scheduler);

    [LibraryImport("scx_rlcore_bridge", EntryPoint = "select_cpu")]
    public static partial int SelectCpu(nuint scheduler, int pid, int cpu, ulong flags);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "notify_complete")]
    public static partial int NotifyComplete(nuint scheduler, ulong nrPending);

    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_nr_online_cpus")]
    public static partial ulong GetNrOnlineCpus(nuint scheduler);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "shutdown")]
    public static partial void Shutdown(nuint scheduler);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "exited")]
    public static partial int Exited(nuint scheduler);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_user_dispatches_count")]
    public static partial ulong GetUserDispatchesCount(nuint scheduler);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_kernel_dispatches_count")]
    public static partial ulong GetKernelDispatchesCount(nuint scheduler);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_cancel_dispatches_count")]
    public static partial ulong GetCancelDispatchesCount(nuint scheduler);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_bounce_dispatches_count")]
    public static partial ulong GetBounceDispatchesCount(nuint scheduler);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_failed_dispatches_count")]
    public static partial ulong GetFailedDispatchesCount(nuint scheduler);
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "get_scheduler_congested_count")]
    public static  partial ulong GetSchedulerCongestedCount(nuint scheduler);
    
    
    [LibraryImport("scx_rlcore_bridge", EntryPoint = "free_bpf_schedular")]
    public static partial void Free(nuint scheduler);
}
