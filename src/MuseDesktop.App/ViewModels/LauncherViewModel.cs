using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MuseDesktop.Core.Models;

namespace MuseDesktop.App.ViewModels;

public enum ProfileFilterMode
{
    All,
    Running,
    Idle
}

// ViewModel for Muse Desktop Launcher: manages multi-account Muse profile cards, status filters,
// and free-form Split View profile pairing (e.g., Muse Work + Muse Personal).
public sealed partial class LauncherViewModel : ObservableObject
{
    private List<ProfileCardViewModel> _snapshot = [];

    public LauncherViewModel(MainViewModel shell)
    {
        Shell = shell;
    }

    public MainViewModel Shell { get; }

    public ObservableCollection<ProfileCardViewModel> AllProfiles { get; } = [];
    public ObservableCollection<ProfileCardViewModel> FilteredProfiles { get; } = [];

    [ObservableProperty] private ProfileFilterMode _filterMode = ProfileFilterMode.All;
    [ObservableProperty] private ProfileCardViewModel? _selectedSplitLeft;
    [ObservableProperty] private ProfileCardViewModel? _selectedSplitRight;
    [ObservableProperty] private int _totalAccountCount;
    [ObservableProperty] private int _runningAccountCount;
    [ObservableProperty] private int _idleAccountCount;

    public bool IsFilterAll => FilterMode == ProfileFilterMode.All;
    public bool IsFilterRunning => FilterMode == ProfileFilterMode.Running;
    public bool IsFilterIdle => FilterMode == ProfileFilterMode.Idle;
    public bool HasRunningWorkspaces => RunningAccountCount > 0;
    public bool HasNoFilteredProfiles => FilteredProfiles.Count == 0;

    public string AllFilterLabel => $"All ({TotalAccountCount})";
    public string RunningFilterLabel => $"Running ({RunningAccountCount})";
    public string IdleFilterLabel => $"Idle ({IdleAccountCount})";

    public string SummaryDisplay => RunningAccountCount > 0
        ? $"{TotalAccountCount} accounts · {RunningAccountCount} running"
        : $"{TotalAccountCount} accounts · Ready";

    public bool CanLaunchSplit =>
        !Shell.IsWebView2Missing &&
        SelectedSplitLeft is not null &&
        SelectedSplitRight is not null &&
        !SelectedSplitLeft.Id.Equals(SelectedSplitRight.Id, StringComparison.OrdinalIgnoreCase);

    partial void OnFilterModeChanged(ProfileFilterMode value)
    {
        ApplyFilter();
        OnPropertyChanged(nameof(IsFilterAll));
        OnPropertyChanged(nameof(IsFilterRunning));
        OnPropertyChanged(nameof(IsFilterIdle));
    }

    partial void OnSelectedSplitLeftChanged(ProfileCardViewModel? value) =>
        OnPropertyChanged(nameof(CanLaunchSplit));

    partial void OnSelectedSplitRightChanged(ProfileCardViewModel? value) =>
        OnPropertyChanged(nameof(CanLaunchSplit));

    public void NotifyWebView2AvailabilityChanged() =>
        OnPropertyChanged(nameof(CanLaunchSplit));

    public void Reload(IReadOnlyList<AccountProfile> profiles, IReadOnlySet<string> runningProfileIds)
    {
        var previousLeftId = SelectedSplitLeft?.Id;
        var previousRightId = SelectedSplitRight?.Id;

        var cards = profiles
            .Select(p => new ProfileCardViewModel(p, runningProfileIds.Contains(p.Id), profiles.Count))
            .ToList();

        _snapshot = cards;

        AllProfiles.Clear();
        foreach (var card in cards)
            AllProfiles.Add(card);

        TotalAccountCount = cards.Count;
        RunningAccountCount = cards.Count(c => c.IsRunning);
        IdleAccountCount = cards.Count(c => !c.IsRunning);

        ApplyFilter();

        // Preserve user's Split pair selection if still valid, otherwise default to first two distinct Muse accounts.
        var left = cards.FirstOrDefault(c => c.Id.Equals(previousLeftId, StringComparison.OrdinalIgnoreCase))
            ?? cards.FirstOrDefault();

        var right = cards.FirstOrDefault(c => c.Id.Equals(previousRightId, StringComparison.OrdinalIgnoreCase) &&
                                              (left is null || !c.Id.Equals(left.Id, StringComparison.OrdinalIgnoreCase)))
            ?? cards.FirstOrDefault(c => left is null || !c.Id.Equals(left.Id, StringComparison.OrdinalIgnoreCase));

        SelectedSplitLeft = left;
        SelectedSplitRight = right;

        OnPropertyChanged(nameof(AllFilterLabel));
        OnPropertyChanged(nameof(RunningFilterLabel));
        OnPropertyChanged(nameof(IdleFilterLabel));
        OnPropertyChanged(nameof(SummaryDisplay));
        OnPropertyChanged(nameof(HasRunningWorkspaces));
        OnPropertyChanged(nameof(CanLaunchSplit));
    }

    private void ApplyFilter()
    {
        FilteredProfiles.Clear();
        foreach (var card in _snapshot)
        {
            var include = FilterMode switch
            {
                ProfileFilterMode.Running => card.IsRunning,
                ProfileFilterMode.Idle => !card.IsRunning,
                _ => true
            };

            if (include)
                FilteredProfiles.Add(card);
        }

        OnPropertyChanged(nameof(HasNoFilteredProfiles));
    }
}
