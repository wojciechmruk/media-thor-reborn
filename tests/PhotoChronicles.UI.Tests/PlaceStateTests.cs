using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;
using PhotoChronicles.UI.Sample;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI.Tests;

public sealed class PlaceStateTests : IAsyncLifetime
{
    private readonly StubFinder _finder = new();
    private readonly ServiceProvider _services;
    private readonly AsyncServiceScope _scope;

    public PlaceStateTests()
    {
        _services = new ServiceCollection()
            .AddPhotoChroniclesUi()
            .AddSampleData()
            .AddSingleton<IPlaceFinder>(_finder)
            .AddSingleton<IPlanRepository, StubPlan>()
            .BuildServiceProvider();
        _scope = _services.CreateAsyncScope();
    }

    private PlaceState State => _scope.ServiceProvider.GetRequiredService<PlaceState>();

    public async Task InitializeAsync()
    {
        await _scope.ServiceProvider.GetRequiredService<LibraryState>().LoadAsync();
        await State.UpdateAsync();
    }

    [Fact]
    public async Task Find_SendsOnlyPositionsOfFilesWithoutAName()
    {
        Assert.Equal(1, State.NewAreaCount);

        await State.FindAsync();

        Assert.Equal([StubPlan.Unnamed], _finder.Asked);
    }

    [Fact]
    public async Task Find_Offline_ShowsErrorAndAllowsNextTry()
    {
        _finder.Failure = new HttpRequestException("offline");

        await State.FindAsync();

        Assert.Equal(("offline", true, false), (State.Error, State.CanFind, State.IsRunning));
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _services.DisposeAsync();
    }

    private sealed class StubFinder : IPlaceFinder
    {
        public IReadOnlyCollection<GeoPoint> Asked { get; private set; } = [];

        public Exception? Failure { get; set; }

        public Task FindAsync(
            IReadOnlyCollection<GeoPoint> points, IProgress<PlaceProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Asked = points;
            return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
        }
    }

    private sealed class StubPlan : IPlanRepository
    {
        public static readonly GeoPoint Unnamed = new(10, 10);

        private readonly SamplePlanRepository _sample = new();

        public async Task<IReadOnlyList<PlanItem>> GetPlanAsync(
            string sourceRoot, CancellationToken cancellationToken = default)
        {
            var item = (await _sample.GetPlanAsync(sourceRoot, cancellationToken))[0];
            return
            [
                item with { Id = 1, EventName = "", Location = Unnamed },
                item with { Id = 2, EventName = "Malta", Location = new GeoPoint(20, 20) },
                item with { Id = 3, EventName = "", Location = new GeoPoint(30, 30), Status = PlanStatus.Duplicate },
                item with { Id = 4, EventName = "", Location = null },
            ];
        }

        public Task<IReadOnlyList<PlanInput>> GetInputsAsync(string sourceRoot, CancellationToken cancellationToken = default) =>
            _sample.GetInputsAsync(sourceRoot, cancellationToken);

        public Task<IReadOnlySet<string>> GetArchivedHashesAsync(string targetRoot, CancellationToken cancellationToken = default) =>
            _sample.GetArchivedHashesAsync(targetRoot, cancellationToken);

        public Task SaveAsync(IReadOnlyCollection<PlanDecision> decisions, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SetIncludedAsync(IReadOnlyCollection<long> fileIds, bool isIncluded, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SetPreferredAsync(long fileId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<IReadOnlyList<Core.Metadata.DateCandidate>> GetDatesAsync(long fileId, CancellationToken cancellationToken = default) =>
            _sample.GetDatesAsync(fileId, cancellationToken);

        public Task SetDateAsync(long fileId, Core.Metadata.DateCandidate? date, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
