namespace Scx.Net.Core;

public interface IBpfScheduler : IDisposable
{
    /// <summary>
    /// Counter of the online CPUs.
    /// </summary>
    public ulong CpusOnline { get; }
    
    /// <summary>
    /// Counter of currently running tasks.
    /// </summary>
    public ulong RunningCount { get; }
    
    /// <summary>
    /// Counter of queued tasks.
    /// </summary>
    public ulong QueuedCount { get; }
    
    /// <summary>
    /// Counter of user dispatch events.
    /// </summary>
    public ulong UserDispatchesCount { get; }
    
    /// <summary>
    /// Number of user kernel events.
    /// </summary>
    public ulong KernelDispatchesCount { get; }
    
    /// <summary>
    /// Counter of cancel dispatch events.
    /// </summary>
    public ulong CancelDispatchesCount { get; }
    
    /// <summary>
    /// Counter of dispatches bounced to the shared DSQ.
    /// </summary>
    public ulong BounceDispatchesCount { get; }
    
    /// <summary>
    /// Counter of failed dispatch events.
    /// </summary>
    public ulong FailedDispatchesCount { get; }
    
    /// <summary>
    /// Counter of scheduler congestion events.
    /// </summary>
    public ulong SchedulerCongestedCount { get; }
    
    /// <summary>
    /// Read exit code from the BPF part.
    /// </summary>
    public bool Exited { get; }
    
    
    public int Init(Action<BpfSchedulerOptions> configure);

    /// <summary>
    /// Notify the BPF component that the user-space scheduler has completed its scheduling cycle,
    /// updating the amount tasks that are still pending.
    ///
    /// Any scheduler must use this method at some point, otherwise the
    /// BPF component will keep waking-up the user-space scheduler in a
    /// busy loop, causing unnecessary high CPU consumption.
    /// </summary>
    /// <param name="pendingCount">Amount of pending tasks</param>
    public void NotifyComplete(ulong pendingCount);

    /// <summary>
    /// Picks an idle CPU for the target PID.
    /// </summary>
    /// <param name="pid">Target PID</param>
    /// <param name="cpu"></param>
    /// <param name="flags"></param>
    /// <returns></returns>
    public int SelectCpu(int pid, int cpu, ulong flags);

    /// <summary>
    /// Receive a task to be scheduled from the BPF dispatcher.
    /// </summary>
    /// <param name="task">
    /// Returned first task from BPF Dispatcher if queue is not empty.
    /// Empty QueuedTask struct otherwise.
    /// </param>
    /// <returns>0 on success, nonzero otherwise.</returns>
    public int TryDequeueTask(out QueuedTask task);

    /// <summary>
    /// Send a task to dispatcher
    /// </summary>
    /// <param name="task"></param>
    /// <returns>0 on success, nonzero otherwise.</returns>
    public int DispatchTask(ref readonly DispatchedTask task);

    /// <summary>
    /// Called on exit to shudown and report exit message from the BPF part.
    /// </summary>
    /// <returns></returns>
    public int ShutdownAndReport();
}
