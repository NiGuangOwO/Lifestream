using Dalamud.Plugin.Ipc;
using ECommons.Configuration;
using ECommons.Events;
using ECommons.GameHelpers;

namespace Lifestream.IPC;

public class WotsitManager : IDisposable
{
    // Map from registered Guid string to the entry.
    private readonly Dictionary<string, WotsitEntry> _registered = [];
    private HashSet<WotsitEntry> _lastEntries = [];
    private bool _pendingReinitAfterTerritoryChange;

    private readonly ICallGateSubscriber<bool> _faAvailable;
    private readonly ICallGateSubscriber<string, bool> _faInvoke;
    private ICallGateSubscriber<string, string, string, uint, string>? _faRegisterWithSearch;

    private WotsitManager()
    {
        _faAvailable = Svc.PluginInterface.GetIpcSubscriber<bool>("FA.Available");
        _faAvailable.Subscribe(OnAvailable);
        _faInvoke = Svc.PluginInterface.GetIpcSubscriber<string, bool>("FA.Invoke");
        _faInvoke.Subscribe(HandleInvoke);
        // To handle (re)logins (and plugin reloads).
        ProperOnLogin.RegisterAvailable(OnLogin, true);
        // To handle logouts and clear all entries.
        Svc.ClientState.Logout += OnLogout;
        // To catch new config options, address book entries, aliases, etc.
        EzConfig.OnSave += ConfigSaved;
        // To periodically reload generated entries.
        Svc.ClientState.TerritoryChanged += TerritoryChanged;
    }

    public void Dispose()
    {
        ClearPendingTerritoryReinit();
        ClearWotsit();
        _faAvailable?.Unsubscribe(OnAvailable);
        _faInvoke?.Unsubscribe(HandleInvoke);
        ProperOnLogin.Unregister(OnLogin);
        Svc.ClientState.Logout -= OnLogout;
        EzConfig.OnSave -= ConfigSaved;
        Svc.ClientState.TerritoryChanged -= TerritoryChanged;
        GC.SuppressFinalize(this);
    }

    private void HandleInvoke(string id)
    {
        if(!_registered.TryGetValue(id, out var entry))
        {
            return;
        }

        PluginLog.Debug($"WotsitManager: Received FA.Invoke(\"{id}\") => {entry.DisplayName}");
        try
        {
            entry.Callback.DynamicInvoke();
        }
        catch(Exception e)
        {
            DuoLog.Error($"Wotsit 调用失败：FA.Invoke(\"{id}\") ({entry.DisplayName}): {e}");
        }
    }

    public void TryClearWotsit()
    {
        try
        {
            ClearWotsit();
        }
        catch(Exception e)
        {
            PluginLog.Warning($"WotsitManager: Failed to clear wotsit: {e}");
        }
    }

    private void ClearWotsit()
    {
        _lastEntries = [];
        if(Utils.WotsitInstalled())
        {
            var faUnregisterAll = Svc.PluginInterface.GetIpcSubscriber<string, bool>("FA.UnregisterAll");
            faUnregisterAll!.InvokeFunc(P.Name);
            PluginLog.Debug($"WotsitManager: Invoked FA.UnregisterAll(\"{P.Name}\")");
        }
        _registered.Clear();
    }

    private void OnAvailable()
    {
        PluginLog.Debug("WotsitManager: FA.Available triggered, forcing re-registration");
        MaybeTryInit(true);
    }

    private void OnLogin()
    {
        ClearPendingTerritoryReinit();
        PluginLog.Debug("WotsitManager: ProperOnLogin.Available triggered, forcing re-registration");
        MaybeTryInit(true);
    }

    private void OnLogout(int type, int code)
    {
        ClearPendingTerritoryReinit();
        PluginLog.Debug("WotsitManager: ClientState.Logout triggered, clearing wotsit");
        TryClearWotsit();
    }

    private void ConfigSaved()
    {
        if(!Player.Available)
        {
            return;
        }
        PluginLog.Debug("WotsitManager: Config saved, attempting re-registration");
        MaybeTryInit(false);
    }

    private void TerritoryChanged(uint territory)
    {
        if(Player.Available)
        {
            ClearPendingTerritoryReinit();
            PluginLog.Debug($"WotsitManager: Territory changed to {territory}, attempting re-registration");
            MaybeTryInit(false);
        }
        else if(!_pendingReinitAfterTerritoryChange)
        {
            _pendingReinitAfterTerritoryChange = true;
            Svc.Framework.Update += OnFrameworkUpdateAfterTerritoryChange;
            PluginLog.Debug($"WotsitManager: Territory changed to {territory} while player unavailable, deferring re-registration");
        }
    }

    private void OnFrameworkUpdateAfterTerritoryChange(object _)
    {
        if(!_pendingReinitAfterTerritoryChange)
        {
            Svc.Framework.Update -= OnFrameworkUpdateAfterTerritoryChange;
            return;
        }
        if(!Player.Available)
        {
            return;
        }
        ClearPendingTerritoryReinit();
        PluginLog.Debug("WotsitManager: Player available after territory change, attempting re-registration");
        MaybeTryInit(false);
    }

    private void ClearPendingTerritoryReinit()
    {
        if(_pendingReinitAfterTerritoryChange)
        {
            _pendingReinitAfterTerritoryChange = false;
            Svc.Framework.Update -= OnFrameworkUpdateAfterTerritoryChange;
        }
    }

    public void MaybeTryInit(bool force = false)
    {
        if(!C.WotsitIntegrationEnabled || !Utils.WotsitInstalled())
        {
            return;
        }

        try
        {
            Init(force);
        }
        catch(Exception e)
        {
            PluginLog.Verbose($"WotsitManager: Failed to initialize: {e.ToStringFull()}");
        }
    }

    private void Init(bool force = false)
    {
        var newEntries = WotsitEntryGenerator.Generate().ToHashSet();
        if(!force && _lastEntries.Count != 0 && newEntries.SetEquals(_lastEntries))
        {
            PluginLog.Debug("WotsitManager: Entries have not changed, skipping re-registration");
            return;
        }
#if DEBUG
        // Log the actual differences for debugging.
        if (_lastEntries.Count > 0)
        {
            foreach (var added in newEntries.Except(_lastEntries).ToArray())
            {
                PluginLog.Debug($"WotsitManager: New entry: {added}");
            }
            foreach (var removed in _lastEntries.Except(newEntries).ToArray())
            {
                PluginLog.Debug($"WotsitManager: Removed entry: {removed}");
            }
        }
#endif
        ClearWotsit();
        _lastEntries = newEntries;

        _faRegisterWithSearch = Svc.PluginInterface.GetIpcSubscriber<string, string, string, uint, string>("FA.RegisterWithSearch");

        foreach(var entry in newEntries)
        {
            var id = _faRegisterWithSearch!.InvokeFunc(P.Name, entry.DisplayName, $"{P.Name} {entry.SearchString} {entry.DisplayName}", entry.IconId);
            _registered.Add(id, entry);
            PluginLog.Debug($"WotsitManager: Invoked FA.RegisterWithSearch(\"{P.Name}\", \"{entry.DisplayName}\", \"{entry.SearchString}\", {entry.IconId}) => {id}");
        }
    }
}
