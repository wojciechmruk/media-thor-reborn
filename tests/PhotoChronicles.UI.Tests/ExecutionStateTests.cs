using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Execution;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.UI.Sample;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI.Tests;

public sealed class ExecutionStateTests : IDisposable
{
    private readonly StubExecutor _executor = new();
    private readonly ServiceProvider _services;
    private readonly IServiceScope _scope;

    public ExecutionStateTests()
    {
        _services = new ServiceCollection()
            .AddPhotoChroniclesUi()
            .AddSampleData()
            .AddSingleton<IExecutor>(_executor)
            .BuildServiceProvider();
        _scope = _services.CreateScope();
    }

    private ExecutionState State => _scope.ServiceProvider.GetRequiredService<ExecutionState>();

    private LibraryState Library => _scope.ServiceProvider.GetRequiredService<LibraryState>();

    private WorkspaceState Workspace => _scope.ServiceProvider.GetRequiredService<WorkspaceState>();

    [Fact]
    public async Task Execute_WhileRunning_BlocksScanAndSecondRun()
    {
        await Library.LoadAsync();
        var during = (CanExecute: true, CanScan: true);
        _executor.OnExecute = () => during = (State.CanExecute, Library.CanScan);

        await State.ExecuteAsync();

        Assert.Equal((false, false), during);
        Assert.Equal(3, State.LastResult?.CopiedFiles);
        Assert.True(State.CanExecute && Library.CanScan && !State.IsRunning);
    }

    [Fact]
    public async Task Execute_Failed_ShowsErrorAndAllowsNextTry()
    {
        await Library.LoadAsync();
        _executor.OnExecute = () => throw new IOException("disk gone");

        await State.ExecuteAsync();

        Assert.Equal(("disk gone", true), (State.Error, State.CanExecute));
    }

    [Fact]
    public async Task Execute_NoSource_DoesNothing()
    {
        await Library.LoadAsync();
        await Workspace.SetFolderAsync(FolderRole.Source, "");

        await State.ExecuteAsync();

        Assert.Null(State.LastResult);
    }

    public void Dispose()
    {
        _scope.Dispose();
        _services.Dispose();
    }

    private sealed class StubExecutor : IExecutor
    {
        public Action? OnExecute { get; set; }

        public Task<ExecutionResult> ExecuteAsync(
            string sourceRoot, string targetRoot, ExecutionMode mode, IProgress<ExecutionProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            OnExecute?.Invoke();
            return Task.FromResult(new ExecutionResult(3, 3, false, []));
        }

        public Task<UndoResult> UndoAsync(SessionInfo session, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UndoResult(0, 0, []));
    }
}
