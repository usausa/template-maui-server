namespace Template.MobileServer.Web.Components.Pages;

using Microsoft.AspNetCore.Components;

using MudBlazor;

using Template.MobileServer.Web.Components.Dialogs;
using Template.MobileServer.Web.Components.Shared;
using Template.MobileServer.Web.Components.Telemetry;
using Template.MobileServer.Web.Services;
using Template.MobileServer.Web.Telemetry;

public sealed partial class DashboardPage
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(10);

    private const int ErrorLimit = 10;

    private RefreshTimer refreshTimer = default!;

    private TelemetryDeviceSummary[] devices = [];

    private Dictionary<string, string> names = [];

    private Dictionary<string, int> pending = [];

    private TelemetryErrorEntry[] errors = [];

    private double[] ingestHistory = [];

    private string? search;

    private int enabledCount;

    private int receivingCount;

    private int stoppedCount;

    private int noDataCount;

    private int errorCount;

    private int crashCount;

    private int lowBatteryCount;

    private int ingestRate;

    //--------------------------------------------------------------------------------
    // Property
    //--------------------------------------------------------------------------------

    [Inject]
    public required TimeProvider TimeProvider { get; set; }

    [Inject]
    public required RefreshTimerFactory RefreshTimerFactory { get; set; }

    [Inject]
    public required TelemetryDeviceRegistry Registry { get; set; }

    [Inject]
    public required TelemetryBus Bus { get; set; }

    [Inject]
    public required PushService PushService { get; set; }

    [Inject]
    public required PushNotifier Notifier { get; set; }

    [Inject]
    public required IDialogService DialogService { get; set; }

    [Inject]
    public required ISnackbar Snackbar { get; set; }

    [Inject]
    public required NavigationManager Navigation { get; set; }

    private TelemetryDeviceSummary[] VisibleDevices
    {
        get
        {
            var text = search?.Trim();
            return String.IsNullOrEmpty(text) ? devices : devices.Where(x => IsMatch(x, text)).ToArray();
        }
    }

    private bool HasErrors => errors.Length > 0;

    private bool CanSendAll => !Busy && (enabledCount > 0);

    private string StateSummary => $"受信中 {receivingCount}・途絶 {stoppedCount}・受信なし {noDataCount}";

    private string ReceivingWidth => ToStateRatio(receivingCount);

    private string StoppedWidth => ToStateRatio(stoppedCount);

    private string NoDataX => ToStateRatio(receivingCount + stoppedCount);

    private string NoDataWidth => ToStateRatio(noDataCount);

    private Color ErrorColor => errorCount > 0 ? Color.Warning : Color.Default;

    private Color CrashColor => crashCount > 0 ? Color.Error : Color.Default;

    private Color BatteryColor => lowBatteryCount > 0 ? Color.Error : Color.Default;

    private static string LowBatteryText => $"残量 {ViewHelper.FormatPercent(ViewHelper.BatteryCriticalRatio)} 未満";

    //--------------------------------------------------------------------------------
    // Initialize
    //--------------------------------------------------------------------------------

    protected override void OnInitialized()
    {
        Load();
        Bus.Received += OnReceived;
        Bus.DeviceChanged += OnDeviceChanged;
        Notifier.Changed += OnPushChanged;
        refreshTimer = RefreshTimerFactory.Create(RefreshInterval, RefreshAsync);
    }

    protected override Task OnInitializedAsync() => LoadPendingAsync();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Bus.Received -= OnReceived;
            Bus.DeviceChanged -= OnDeviceChanged;
            Notifier.Changed -= OnPushChanged;
            refreshTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    //--------------------------------------------------------------------------------
    // Event
    //--------------------------------------------------------------------------------

    private void OnReceived(object? sender, TelemetryReceivedEventArgs e) => refreshTimer.Request();

    private void OnDeviceChanged(object? sender, TelemetryDeviceChangedEventArgs e) => refreshTimer.Request();

    private void OnPushChanged(object? sender, EventArgs e) => refreshTimer.Request();

    private Task RefreshAsync() =>
        InvokeAsync(async () =>
        {
            Load();
            await LoadPendingAsync();
            StateHasChanged();
        });

    //--------------------------------------------------------------------------------
    // Action
    //--------------------------------------------------------------------------------

    private Task AddAsync() =>
        RunAsync(async () =>
        {
            var device = await DialogService.ShowDeviceEditDialog("端末の追加", null);
            if (device is null)
            {
                return;
            }

            if (await Registry.AddAsync(device) == DataWriteStatus.Success)
            {
                Snackbar.AddSuccess("追加しました。");
                Load();
            }
            else
            {
                Snackbar.AddError("端末 ID が重複しています。");
            }
        });

    private Task EditAsync(TelemetryDeviceSummary summary) =>
        RunAsync(async () =>
        {
            var device = await DialogService.ShowDeviceEditDialog("端末の編集", summary.Device);
            if (device is null)
            {
                return;
            }

            if (await Registry.UpdateAsync(device) == DataWriteStatus.Success)
            {
                Snackbar.AddSuccess("更新しました。");
            }
            else
            {
                Snackbar.AddError("対象が存在しません。");
            }

            Load();
        });

    private void OpenLogs(TelemetryErrorEntry error)
    {
        var elapsed = TimeProvider.GetUtcNow() - ViewHelper.ToDateTimeOffset(error.TimeUnixNano);
        Navigation.NavigateTo(TelemetryLinks.Logs(error.TerminalId, TelemetryRange.Covering(elapsed), TelemetryLogLevel.Error));
    }

    private Task DeleteAsync(TelemetryDeviceSummary summary) =>
        RunAsync(async () =>
        {
            var device = summary.Device;
            if (!await DialogService.ShowConfirm("端末の削除", $"{device.Name} ({device.TerminalId}) の登録とテレメトリを削除してよろしいですか？送信を続けている端末は、次の受信で登録し直されます。"))
            {
                return;
            }

            if (await Registry.DeleteAsync(device.TerminalId) == DataWriteStatus.Success)
            {
                Snackbar.AddSuccess("削除しました。");
            }
            else
            {
                Snackbar.AddError("対象が存在しません。");
            }

            Load();
        });

    private Task SendAsync(TelemetryDeviceSummary summary) =>
        RunAsync(async () =>
        {
            if (await DialogService.ShowPushSendDialog($"{summary.Device.Name} へ通知") is not { } content)
            {
                return;
            }

            var messages = await Notifier.SendAsync(summary.Device.TerminalId, content.Title, content.Body);
            if (messages.Count > 0)
            {
                Snackbar.AddSuccess("送信しました。");
            }
            else
            {
                Snackbar.AddError("送信先の端末がありません。");
            }

            await LoadPendingAsync();
        });

    private Task SendAllAsync() =>
        RunAsync(async () =>
        {
            if (await DialogService.ShowPushSendDialog("全端末へ通知") is not { } content)
            {
                return;
            }

            var messages = await Notifier.SendAsync(null, content.Title, content.Body);
            if (messages.Count > 0)
            {
                Snackbar.AddSuccess($"{messages.Count} 台へ送信しました。");
            }
            else
            {
                Snackbar.AddError("送信先の端末がありません。");
            }

            await LoadPendingAsync();
        });

    //--------------------------------------------------------------------------------
    // Load
    //--------------------------------------------------------------------------------

    private void Load()
    {
        devices = Registry.Devices
            .OrderBy(static x => x.Device.Name, StringComparer.CurrentCulture)
            .ThenBy(static x => x.Device.TerminalId, StringComparer.Ordinal)
            .ToArray();
        names = devices.ToDictionary(static x => x.Device.TerminalId, static x => x.Device.Name, StringComparer.Ordinal);
        var enabled = devices.Where(static x => x.Device.IsEnabled).ToArray();
        var enabledIds = enabled.Select(static x => x.Device.TerminalId).ToHashSet(StringComparer.Ordinal);
        errors = Registry.RecentErrors.Where(x => enabledIds.Contains(x.TerminalId)).Take(ErrorLimit).ToArray();

        var history = Registry.IngestHistory;
        ingestHistory = history.Select(static x => (double)x).ToArray();
        ingestRate = history.Count > 1 ? history[^2] : 0;

        var states = enabled.Select(Registry.GetState).ToArray();
        enabledCount = enabled.Length;
        receivingCount = states.Count(static x => x == TelemetryDeviceState.Receiving);
        stoppedCount = states.Count(static x => x == TelemetryDeviceState.Stopped);
        noDataCount = states.Count(static x => x == TelemetryDeviceState.NoData);
        errorCount = enabled.Sum(static x => x.ErrorCount);
        crashCount = enabled.Sum(static x => x.CrashCount);
        lowBatteryCount = enabled.Count(static x => x.Battery is { } battery && (ViewHelper.BatteryLevel(battery.Value) == TelemetryLevel.Critical));
    }

    private async Task LoadPendingAsync()
    {
        var summary = await PushService.QueryPendingSummaryAsync();
        pending = summary.ToDictionary(static x => x.TerminalId, static x => x.Count, StringComparer.Ordinal);
    }

    private static bool IsMatch(TelemetryDeviceSummary device, string text) =>
        device.Device.TerminalId.Contains(text, StringComparison.OrdinalIgnoreCase) ||
        device.Device.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
        (device.Device.GroupName?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false);

    //--------------------------------------------------------------------------------
    // Format
    //--------------------------------------------------------------------------------

    private string StateText(TelemetryDeviceSummary device) => ViewHelper.FormatState(Registry.GetState(device));

    private Color StateColor(TelemetryDeviceSummary device) => ViewHelper.StateColor(Registry.GetState(device));

    private Variant StateVariant(TelemetryDeviceSummary device) => ViewHelper.StateVariant(Registry.GetState(device));

    private bool CanSend(TelemetryDeviceSummary device) => !Busy && device.Device.IsEnabled;

    private static string TelemetryLink(TelemetryDeviceSummary device) => TelemetryLinks.Device(device.Device.TerminalId);

    private static string RowClass(TelemetryDeviceSummary device) =>
        device.Device.IsEnabled ? "device-row" : "device-row device-disabled";

    private static string FormatCaption(TelemetryDeviceSummary device) =>
        device.Device.GroupName is { Length: > 0 } group ? $"{device.Device.TerminalId} / {group}" : device.Device.TerminalId;

    private static string FormatModel(TelemetryDeviceSummary device) => device.Info?.Model ?? string.Empty;

    private static string FormatPlatform(TelemetryDeviceSummary device) =>
        device.Info is { } info ? $"{info.OsName} {info.OsVersion}・アプリ {info.ServiceVersion}" : string.Empty;

    private string FormatLastReceived(TelemetryDeviceSummary device) =>
        device.Info is { } info ? ViewHelper.FormatElapsed(TimeProvider.GetUtcNow() - ViewHelper.ToDateTimeOffset(info.LastReceivedAt)) : string.Empty;

    private static string FormatLastReceivedTime(TelemetryDeviceSummary device) =>
        device.Info is { } info ? ViewHelper.FormatTime(info.LastReceivedAt) : string.Empty;

    private string FindName(string terminalId) => names.GetValueOrDefault(terminalId, terminalId);

    private int PendingCount(TelemetryDeviceSummary device) => pending.GetValueOrDefault(device.Device.TerminalId);

    private string ToStateRatio(int count)
    {
        var total = receivingCount + stoppedCount + noDataCount;
        return total == 0 ? "0" : FormattableString.Invariant($"{count * 100d / total:0.###}%");
    }
}
