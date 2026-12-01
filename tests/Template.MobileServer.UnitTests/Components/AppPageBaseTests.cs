namespace Template.MobileServer.Components;

using Bunit;

using Template.MobileServer.Web.Components;

public sealed class AppPageBaseTests : MudBlazorTestBase
{
    [Fact]
    public async Task RunIgnoresCallWhileBusy()
    {
        // Arrange
        var cut = Render<TestPage>();
        var source = new TaskCompletionSource();
        var calls = 0;
        var first = cut.InvokeAsync(() => cut.Instance.Run(() => source.Task));

        // Act
        await cut.InvokeAsync(() => cut.Instance.Run(() =>
        {
            calls++;
            return Task.CompletedTask;
        }));
        var guarded = cut.Instance.Guarded;
        var busy = cut.Instance.PageBusy;
        source.SetResult();
        await first;

        // Assert
        Assert.True(guarded);
        Assert.True(busy);
        Assert.Equal(0, calls);
        Assert.False(cut.Instance.PageBusy);
    }

    [Fact]
    public async Task RunResetsBusyWhenActionThrows()
    {
        // Arrange
        var cut = Render<TestPage>();
        var calls = 0;

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.Run(static () => throw new InvalidOperationException())));
        await cut.InvokeAsync(() => cut.Instance.Run(() =>
        {
            calls++;
            return Task.CompletedTask;
        }));

        // Assert
        Assert.False(cut.Instance.Guarded);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task RunRunsAgainRightAfterFinished()
    {
        // Arrange
        var cut = Render<TestPage>();
        var calls = 0;
        Task Action()
        {
            calls++;
            return Task.CompletedTask;
        }

        // Act
        await cut.InvokeAsync(() => cut.Instance.Run(Action));
        await cut.InvokeAsync(() => cut.Instance.Run(Action));

        // Assert
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task LoadResetsBusyWhenFailed()
    {
        // Arrange
        var cut = Render<TestPage>();
        var source = new TaskCompletionSource();
        var loading = cut.InvokeAsync(() => cut.Instance.Load(() => source.Task));
        var busy = cut.Instance.PageBusy;

        // Act
        source.SetException(new InvalidOperationException());

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => loading);
        Assert.True(busy);
        Assert.False(cut.Instance.PageBusy);
    }

    [Fact]
    public async Task WriteReloadsAfterOperation()
    {
        // Arrange
        var cut = Render<TestPage>();
        var steps = new List<string>();

        // Act
        await cut.InvokeAsync(() => cut.Instance.Write(
            () =>
            {
                steps.Add("write");
                return Task.CompletedTask;
            },
            () =>
            {
                steps.Add("reload");
                return Task.CompletedTask;
            }));

        // Assert
        Assert.Equal(["write", "reload"], steps);
        Assert.False(cut.Instance.PageBusy);
    }

    [Fact]
    public async Task WriteResetsBusyWhenFailed()
    {
        // Arrange
        var cut = Render<TestPage>();
        var reloaded = false;

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.Write(
            static () => throw new InvalidOperationException(),
            () =>
            {
                reloaded = true;
                return Task.CompletedTask;
            })));

        // Assert
        Assert.False(reloaded);
        Assert.False(cut.Instance.PageBusy);
    }

    [Fact]
    public void CancellationTokenIsCanceledWhenDisposed()
    {
        // Arrange
        var cut = Render<TestPage>();
        var token = cut.Instance.Token;

        // Act
        cut.Instance.Dispose();

        // Assert
        Assert.True(token.IsCancellationRequested);
    }

    public sealed class TestPage : AppPageBase
    {
        public bool Guarded => Busy;

        public bool PageBusy => IsBusy;

        public CancellationToken Token => CancellationToken;

        public Task Run(Func<Task> action) => RunAsync(action);

        public Task Load(Func<Task> load) => LoadAsync(load);

        public Task Write(Func<Task> operation, Func<Task> reload) => WriteAsync(operation, reload);
    }
}
