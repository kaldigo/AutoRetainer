using AutoRetainerAPI.Configuration;
using Dalamud.Plugin.Ipc.Exceptions;
using ECommons.Throttlers;

namespace AutoRetainer.Scheduler;

internal static class ArtisanManager
{

    internal static bool WasPaused = false;
    private static bool stoppedByUser;
    internal static bool MayStart => C.ArtisanIntegration && !stoppedByUser;
    internal static void LatchStop() => stoppedByUser = C.ArtisanIntegration;

    internal static void ArtisanTick()
    {
        if(!C.ArtisanIntegration) stoppedByUser = false;
        if(MayStart)
        {
            if(IsCurrentlyOperating() && MultiMode.EnsureCharacterValidity(true))
            {
                try
                {
                    var bell = Utils.GetReachableRetainerBell(true);
                    if(AnyRetainersAvailable() && bell != null)
                    {
                        if(!WasPaused)
                        {
                            Artisan.SetStopRequest(true);
                            WasPaused = true;
                        }

                        if(!SchedulerMain.PluginEnabled || SchedulerMain.Reason != PluginEnableReason.Artisan)
                        {
                            SchedulerMain.EnablePlugin(PluginEnableReason.Artisan);
                            DebugLog($"Enabling AutoRetainer because of Artisan integration");
                        }
                    }
                }
                catch(IpcNotReadyError) { }
                catch(Exception ex)
                {
                    {
                        ex.Log();
                    }
                }
            }
        }
        if(WasPaused && (!MayStart || !AnyRetainersAvailable()))
        {
            if(IsOccupied() || P.TaskManager.IsBusy || Modules.CompanionPolicy.SubmissionPending
                || (!MayStart && SchedulerMain.PluginEnabledInternal))
            {
                EzThrottler.Throttle("ArtisanCanReenableOccupied", 2500, true);
                return;
            }
            if(!EzThrottler.Check("ArtisanCanReenableOccupied")) return;
            try
            {
                Artisan.SetStopRequest(false);
                WasPaused = false;
            }
            catch(IpcNotReadyError) { }
            catch(Exception ex) { ex.Log(); }
        }
    }

    internal static bool AnyRetainersAvailable()
    {
        if(C.OfflineData.TryGetFirst(x => x.CID == Svc.ClientState.LocalContentId, out var data))
        {
            return data.GetEnabledRetainers().Any(z => z.GetVentureSecondsRemaining() <= C.UnsyncCompensation);
        }
        return false;
    }

    internal static bool IsCurrentlyOperating()
    {
        try
        {
            return Artisan.IsListRunning() || Artisan.GetEnduranceStatus();
        }
        catch(IpcNotReadyError) { }
        catch(Exception ex)
        {
            ex.LogWarning();
        }
        return false;
    }
}
