using System.Diagnostics;
using Scx.Net.Core;
using Scx.Net.Core.Impl;

Console.WriteLine("Starting...");

const ulong sliceNs = 5_000_000;

var scheduler = new RustcoreBpfScheduler();
scheduler.Init(options => { });

var timestamp = Stopwatch.GetTimestamp();

while (!scheduler.Exited)
{
    DispatchTasks();

    if (Stopwatch.GetElapsedTime(timestamp) > TimeSpan.FromSeconds(1))
    {
        PrintStats();
        timestamp = Stopwatch.GetTimestamp();
    }
}

scheduler.ShutdownAndReport();
scheduler.Dispose();

void DispatchTasks()
{
    var waiting = scheduler.QueuedCount;

    if (scheduler.TryDequeueTask(out var task) == 1)
    {
        var dispatchedTask = new DispatchedTask
        {
            Cpu = task.Cpu,
            Flags = task.Flags,
            EnqCnt = task.EnqCnt,
            Pid = task.Pid,
            SliceNs = sliceNs,
            VTime = task.VTime,
        };

        var cpu = scheduler.SelectCpu(task.Pid, task.Cpu, task.Flags);
        dispatchedTask.Cpu = cpu switch
        {
            >= 0 => cpu,
            _ => RustcoreBpfScheduler.RlCpuAny
        };
        
        dispatchedTask.SliceNs = sliceNs / (waiting + 1);
        
        scheduler.DispatchTask(in dispatchedTask);
    }
    
    scheduler.NotifyComplete(0);
}

void PrintStats()
{
    Span<char> message = stackalloc char[512];
    
    Span<char> user = stackalloc char[64];
    Span<char> kernel = stackalloc char[64];
    Span<char> cancel = stackalloc char[64];
    Span<char> bounce = stackalloc char[64];
    Span<char> failed = stackalloc char[64];
    Span<char> congested = stackalloc char[64];
    
    
    scheduler.UserDispatchesCount.TryFormat(user, out var a);
    scheduler.KernelDispatchesCount.TryFormat(kernel, out var b);
    scheduler.CancelDispatchesCount.TryFormat(cancel, out var c);
    scheduler.BounceDispatchesCount.TryFormat(bounce, out var d);
    scheduler.FailedDispatchesCount.TryFormat(failed, out var e);
    scheduler.SchedulerCongestedCount.TryFormat(congested, out var f);

    message.TryWrite(
        $"user={user[..a]} kernel={kernel[..b]} cancel={cancel[..c]} bounce={bounce[..d]} failed={failed[..e]}  congested={congested[..f]}",
        out var written
    );
    
    Console.WriteLine(message[..written]);
}
