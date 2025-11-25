namespace Scx.Net.Core;

public interface IScheduler
{
    public int DispatchTask(int pid);
    
}
