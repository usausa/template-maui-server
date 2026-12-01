namespace Template.MobileServer.Web.Components;

using Microsoft.AspNetCore.Components;

using Template.MobileServer.Web.Application.Context;

public abstract class AppPageBase : AppComponentBase, IHandleEvent
{
    private CancellationTokenSource? cancellation;

    [Inject]
    private BlazorServiceScope ServiceScope { get; set; } = default!;

    protected bool Busy { get; private set; }

    protected bool IsLoading { get; private set; }

    protected bool IsRunning { get; private set; }

    protected bool IsBusy => IsLoading || IsRunning || Busy;

    protected CancellationToken CancellationToken => (cancellation ??= new CancellationTokenSource()).Token;

    Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem item, object? arg) => HandleEventAsync(item, arg);

    protected async Task HandleEventAsync(EventCallbackWorkItem callback, object? arg)
    {
        using var scope = ServiceScope.Begin();

        var task = callback.InvokeAsync(arg);
        var shouldAwait = task.Status != TaskStatus.RanToCompletion && task.Status != TaskStatus.Canceled;
        StateHasChanged();
        if (shouldAwait)
        {
            try
            {
                await task;
            }
            catch
            {
                if (task.IsCanceled)
                {
                    return;
                }

                throw;
            }

            StateHasChanged();
        }
    }

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        using var scope = ServiceScope.Begin();
        await base.SetParametersAsync(parameters);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && (cancellation is not null))
        {
            cancellation.Cancel();
            cancellation.Dispose();
            cancellation = null;
        }

        base.Dispose(disposing);
    }

    protected async Task RunAsync(Func<Task> action)
    {
        if (Busy)
        {
            return;
        }

        Busy = true;
        try
        {
            await action();
        }
        finally
        {
            Busy = false;
        }
    }

    protected async Task LoadAsync(Func<Task> load)
    {
        IsLoading = true;
        try
        {
            await load();
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task WriteAsync(Func<Task> operation, Func<Task>? reload = null)
    {
        IsRunning = true;
        try
        {
            await operation();
            if (reload is not null)
            {
                await reload();
            }
        }
        finally
        {
            IsRunning = false;
        }
    }
}
