using MixerCore.Interop;
using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Generic;
using System.Threading;

namespace MixerCore.DataModel
{
    public class ProcessWatcherService
    {
        private sealed class ProcessExit : WaitHandle
        {
            internal readonly int Id;
            internal readonly List<Action<int>> Actions = new();

            internal ProcessExit(int id)
            {
                Id = id;
                SafeWaitHandle = new SafeWaitHandle(
                    Kernel32.OpenProcess(Kernel32.ProcessFlags.SYNCHRONIZE, false, id), true);
            }
        }

        private static readonly Dictionary<int, ProcessExit> Watchers = new();
        private static readonly object DispatchGate = new();

        public static void WatchProcess(int processId, Action<int> processQuit)
        {
            lock (Watchers)
            {
                if (Watchers.TryGetValue(processId, out var existing) && !existing.WaitOne(0))
                {
                    existing.Actions.Add(processQuit);
                    return;
                }

                var process = new ProcessExit(processId);
                try
                {
                    if (process.SafeWaitHandle.IsInvalid || process.WaitOne(0))
                    {
                        process.Dispose();
                        return;
                    }
                    process.Actions.Add(processQuit);
                    // Register once per process, without capturing the calling UI context.
                    // The callback takes the same lock before consuming the registration.
                    ThreadPool.UnsafeRegisterWaitForSingleObject(process, OnExit, process,
                        Timeout.Infinite, executeOnlyOnce: true);
                    Watchers[processId] = process;
                }
                catch
                {
                    process.Dispose();
                    throw;
                }
            }
        }

        private static void OnExit(object state, bool timedOut)
        {
            var process = (ProcessExit)state;
            lock (Watchers)
            {
                if (Watchers.TryGetValue(process.Id, out var current) && current == process)
                    Watchers.Remove(process.Id);
            }

            process.Dispose();
            // Preserve serial delivery without holding the registration lock during user code.
            lock (DispatchGate)
            {
                foreach (var action in process.Actions)
                    action(process.Id);
            }
        }
    }
}
