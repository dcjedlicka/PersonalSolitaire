using CommunityToolkit.Mvvm.ComponentModel;

namespace PersonalSolitaire.Navigation;

public sealed partial class Navigator : ObservableObject, INavigator
{
    private ObservableObject? _menu;

    [ObservableProperty]
    public partial ObservableObject? CurrentViewModel { get; private set; }

    /// <summary>Sets the menu screen. Called once at startup, after the menu is built (it needs this navigator).</summary>
    public void SetMenu(ObservableObject menu) => _menu = menu;

    public void NavigateTo(ObservableObject viewModel) => CurrentViewModel = viewModel;

    public void ShowMenu() =>
        CurrentViewModel = _menu ?? throw new InvalidOperationException("SetMenu must be called before ShowMenu.");
}
