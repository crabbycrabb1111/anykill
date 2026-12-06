using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KillAny;

internal sealed class KillEngine
{
    private const string TargetName = "anydesk";

    public void KillAnyDesk()
    {
        Logger.Info("Kill engine started.");

        int killed = KillProcesses("initial");
        int stopped = StopServices();

        for (int i = 1; i <= 4; i++)
        {
            Thread.Sleep(500);
            killed += KillProcesses($"sweep {i}");
        }

        // A service can come back after the process sweep, so stop it once more.
        stopped += StopServices();

        if (killed == 0 && stopped == 0)
            Logger.Info("No AnyDesk targets found (or they were already closed).");
        else
            Logger.Info($"Kill engine finished: {killed} process kill event(s), {stopped} service stop(s).");
    }

    private static int KillProcesses(string phase)
    {
        int killed = 0;
        Process[] processes;

        try
        {
            processes = Process.GetProcesses();
        }
        catch (Exception ex)
        {
            Logger.Error($"{phase}: process list could not be read", ex);
            return 0;
        }

        foreach (Process process in processes)
        {
            try
            {
                string name = process.ProcessName;
                if (!name.Contains(TargetName, StringComparison.OrdinalIgnoreCase))
                    continue;

                int pid = process.Id;
                Logger.Info($"{phase}: AnyDesk process found: {name} (PID {pid})");

                process.Kill(entireProcessTree: true);
                killed++;

                try
                {
                    process.WaitForExit(1500);
                }
                catch
                {
                    // The process may already have exited.
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"{phase}: process kill failed: {ex.GetType().Name}: {ex.Message}");
            }
            finally
            {
                process.Dispose();
            }
        }

        return killed;
    }

    private static int StopServices()
    {
        IntPtr scm = NativeMethods.OpenSCManager(
            null,
            null,
            NativeMethods.SC_MANAGER_CONNECT | NativeMethods.SC_MANAGER_ENUMERATE_SERVICE);

        if (scm == IntPtr.Zero)
        {
            Logger.Warn($"Service manager could not be opened: {NativeMethods.LastErrorText()}");
            return 0;
        }

        try
        {
            uint bytesNeeded = 0;
            uint servicesReturned = 0;
            uint resumeHandle = 0;

            NativeMethods.EnumServicesStatusEx(
                scm,
                NativeMethods.SC_ENUM_PROCESS_INFO,
                NativeMethods.SERVICE_WIN32,
                NativeMethods.SERVICE_STATE_ALL,
                IntPtr.Zero,
                0,
                out bytesNeeded,
                out servicesReturned,
                ref resumeHandle,
                null);

            int firstError = Marshal.GetLastWin32Error();

            if (bytesNeeded == 0)
            {
                Logger.Info($"No service data returned: {new Win32Exception(firstError).Message}");
                return 0;
            }

            IntPtr buffer = Marshal.AllocHGlobal((int)bytesNeeded);
            try
            {
                resumeHandle = 0;

                if (!NativeMethods.EnumServicesStatusEx(
                        scm,
                        NativeMethods.SC_ENUM_PROCESS_INFO,
                        NativeMethods.SERVICE_WIN32,
                        NativeMethods.SERVICE_STATE_ALL,
                        buffer,
                        bytesNeeded,
                        out bytesNeeded,
                        out servicesReturned,
                        ref resumeHandle,
                        null))
                {
                    Logger.Warn($"Service enumeration failed: {NativeMethods.LastErrorText()}");
                    return 0;
                }

                int structSize = Marshal.SizeOf<NativeMethods.ENUM_SERVICE_STATUS_PROCESS>();
                IntPtr cursor = buffer;
                var targets = new List<(string Name, string Display, uint State)>();

                for (uint i = 0; i < servicesReturned; i++)
                {
                    var item = Marshal.PtrToStructure<NativeMethods.ENUM_SERVICE_STATUS_PROCESS>(cursor);
                    string name = Marshal.PtrToStringUni(item.lpServiceName) ?? string.Empty;
                    string display = Marshal.PtrToStringUni(item.lpDisplayName) ?? string.Empty;

                    if (name.Contains(TargetName, StringComparison.OrdinalIgnoreCase) ||
                        display.Contains(TargetName, StringComparison.OrdinalIgnoreCase))
                    {
                        targets.Add((name, display, item.ServiceStatus.dwCurrentState));
                    }

                    cursor = IntPtr.Add(cursor, structSize);
                }

                if (targets.Count == 0)
                {
                    Logger.Info("No AnyDesk service found.");
                    return 0;
                }

                int stoppedCount = 0;
                foreach ((string name, string display, uint state) in targets)
                {
                    Logger.Info($"AnyDesk service found: {name} ({display}), state={state}");
                    if (state == NativeMethods.SERVICE_STOPPED)
                    {
                        Logger.Info($"Service already stopped: {name}");
                        continue;
                    }

                    if (StopService(scm, name))
                        stoppedCount++;
                }

                return stoppedCount;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (Exception ex)
        {
            Logger.Error("Service stop routine failed", ex);
            return 0;
        }
        finally
        {
            NativeMethods.CloseServiceHandle(scm);
        }
    }

    private static bool StopService(IntPtr scm, string name)
    {
        IntPtr service = NativeMethods.OpenService(
            scm,
            name,
            NativeMethods.SERVICE_STOP | NativeMethods.SERVICE_QUERY_STATUS);

        if (service == IntPtr.Zero)
        {
            Logger.Warn($"OpenService failed for {name}: {NativeMethods.LastErrorText()}");
            return false;
        }

        IntPtr queryBuffer = IntPtr.Zero;

        try
        {
            var status = default(NativeMethods.SERVICE_STATUS);
            if (!NativeMethods.ControlService(service, NativeMethods.SERVICE_CONTROL_STOP, ref status))
            {
                int error = Marshal.GetLastWin32Error();
                if (error == NativeMethods.ERROR_SERVICE_NOT_ACTIVE)
                {
                    Logger.Info($"Service was not active: {name}");
                    return true;
                }

                Logger.Warn($"ControlService stop failed for {name}: Win32 {error}: {new Win32Exception(error).Message}");
                return false;
            }

            int structSize = Marshal.SizeOf<NativeMethods.SERVICE_STATUS_PROCESS>();
            queryBuffer = Marshal.AllocHGlobal(structSize);
            var stopwatch = Stopwatch.StartNew();

            while (stopwatch.ElapsedMilliseconds < 3000)
            {
                if (NativeMethods.QueryServiceStatusEx(
                        service,
                        NativeMethods.SC_STATUS_PROCESS_INFO,
                        queryBuffer,
                        (uint)structSize,
                        out _))
                {
                    var processStatus = Marshal.PtrToStructure<NativeMethods.SERVICE_STATUS_PROCESS>(queryBuffer);
                    if (processStatus.dwCurrentState == NativeMethods.SERVICE_STOPPED)
                    {
                        Logger.Info($"Service stopped: {name}");
                        return true;
                    }
                }

                Thread.Sleep(150);
            }

            Logger.Warn($"Service stop timed out: {name}");
            return false;
        }
        catch (Exception ex)
        {
            Logger.Error($"Service stop failed for {name}", ex);
            return false;
        }
        finally
        {
            if (queryBuffer != IntPtr.Zero)
                Marshal.FreeHGlobal(queryBuffer);

            NativeMethods.CloseServiceHandle(service);
        }
    }
}
