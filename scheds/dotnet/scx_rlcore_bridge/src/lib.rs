mod bpf_skel;

use std::cell::UnsafeCell;
pub use bpf_skel::*;
pub mod bpf_intf;

#[rustfmt::skip]
mod bpf;
use std::mem::MaybeUninit;
use std::ptr::null_mut;
use std::time::SystemTime;

use anyhow::Result;
use bpf::*;
use libbpf_rs::OpenObject;
use scx_utils::UserExitInfo;
use scx_utils::libbpf_clap_opts::LibbpfOpts;

use std::ffi::{c_int, c_ulonglong};
use crate::types::mutex;

#[repr(C)]
pub struct BpfSchedulerBurito {
    _priv: [u8; 0],
}

#[repr(C)]
pub struct BridgeQueuedTask {
    pid: c_int,
    cpu: c_int,
    nr_cpus_allowed: c_ulonglong,
    flags: c_ulonglong,
    start_ts: c_ulonglong,
    stop_ts: c_ulonglong,
    exec_runtime: c_ulonglong,
    weight: c_ulonglong,
    vtime: c_ulonglong,
    enq_cnt: c_ulonglong,
}

#[repr(C)]
pub struct BridgeDispatchedTask {
    pid: c_int,
    cpu: c_int,
    flags: c_ulonglong,
    slice_ns: c_ulonglong,
    vtime: c_ulonglong,
    enq_cnt: c_ulonglong,
}

#[unsafe(no_mangle)]
pub extern "C" fn print_hello() {
    println!("Hello");
}

#[unsafe(no_mangle)]
pub extern "C" fn init_bpf_schedular() -> *mut BpfSchedulerBurito {
    let open_opts = LibbpfOpts::default();

    let mut open_obj = MaybeUninit::uninit();

    let sched = BpfScheduler::init(
        &mut open_obj,
        open_opts.clone().into_bpf_open_opts(),
        0,
        false,
        false,
        true,
        50_000_000,
        "test",
    ).unwrap();

    println!("Sched init");

    Box::into_raw(Box::new(sched)).cast()
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn dequeue_task(ptr: *mut BpfSchedulerBurito, out: *mut BridgeQueuedTask) -> c_int
{
    let sched = unsafe { from_ptr(ptr) };
    
    let x = sched.dequeue_task();
    match x {
        Ok(opt) => match opt {
            Some(task) => {
                (*out).pid = task.pid;
                (*out).cpu = task.cpu;
                (*out).nr_cpus_allowed = task.nr_cpus_allowed;
                (*out).flags = task.flags;
                (*out).start_ts = task.start_ts;
                (*out).stop_ts = task.stop_ts;
                (*out).exec_runtime = task.exec_runtime;
                (*out).weight = task.weight;
                (*out).vtime = task.vtime;
                (*out).enq_cnt = task.enq_cnt;
                
                1
            },
            None => 0
        }
        Err(e) => -e
    }
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn dispatch_task(ptr: *mut BpfSchedulerBurito, bridge_task: *mut BridgeDispatchedTask) -> c_int {
    let sched = unsafe { from_ptr(ptr) };
    let task = DispatchedTask {
        pid: (*bridge_task).pid,
        cpu: (*bridge_task).cpu,
        vtime: (*bridge_task).vtime,
        slice_ns: (*bridge_task).slice_ns,
        flags: (*bridge_task).flags,
        enq_cnt: (*bridge_task).enq_cnt,
    };
    
    match sched.dispatch_task(&task) {
        Ok(_) => 0,
        Err(_) => 1,
    }
}

#[unsafe(no_mangle)]
pub extern "C" fn notify_complete(ptr: *mut BpfSchedulerBurito, nr_pending: c_ulonglong) {
    let sched = unsafe { from_ptr(ptr) };
    sched.notify_complete(nr_pending);
}

#[unsafe(no_mangle)]
pub extern "C" fn get_nr_online_cpus(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    let x = *sched.nr_online_cpus_mut();
    println!("CPUs Online: {}", x);
    x
}

#[unsafe(no_mangle)]
pub extern "C" fn get_nr_running(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    *sched.nr_running_mut()
}

#[unsafe(no_mangle)]
pub extern "C" fn get_nr_queued(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    *sched.nr_queued_mut()
}

#[unsafe(no_mangle)]
pub extern "C" fn select_cpu(ptr: *mut BpfSchedulerBurito, pid: c_int, cpu: c_int, flags: c_ulonglong) -> c_int {
    let sched = unsafe { from_ptr(ptr) };
    sched.select_cpu(pid, cpu, flags)
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn exited(ptr: *mut BpfSchedulerBurito) -> c_int {
    let sched = unsafe { from_ptr(ptr) };
    match sched.exited()
    {
        true => 1,
        false => 0
    }
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn get_user_dispatches_count(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    *sched.nr_user_dispatches_mut()
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn get_kernel_dispatches_count(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    *sched.nr_kernel_dispatches_mut()
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn get_cancel_dispatches_count(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    *sched.nr_cancel_dispatches_mut()
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn get_bounce_dispatches_count(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    *sched.nr_bounce_dispatches_mut()
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn get_failed_dispatches_count(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    *sched.nr_failed_dispatches_mut()
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn get_scheduler_congested_count(ptr: *mut BpfSchedulerBurito) -> c_ulonglong {
    let sched = unsafe { from_ptr(ptr) };
    *sched.nr_sched_congested_mut()
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn from_ptr<'_0>(ptr: *mut BpfSchedulerBurito) -> &'_0 mut BpfScheduler<'_0> {
    if ptr.is_null() {
        eprintln!("Fatal error, got NULL BpfScheduler pointer, terminating");
        ::std::process::abort();
    }

    unsafe { &mut *(ptr.cast()) }
}

// This shit returns some struct, I will return null, idgaf
#[unsafe(no_mangle)]
pub extern "C" fn shutdown(ptr: *mut BpfSchedulerBurito) {
    let sched = unsafe { from_ptr(ptr) };
    _ = sched.shutdown_and_report().unwrap();
}

#[unsafe(no_mangle)]
pub extern "C" fn free_bpf_schedular(ptr: *mut BpfSchedulerBurito) {
    println!("Sched Free");
    // Nie wiem co tu zrobić, poniższa linijka mi crashuje jak robię stackalloc z C#

    // unsafe { drop::<Box<BpfScheduler<'_>>>(Box::from_raw(x)) };
}
