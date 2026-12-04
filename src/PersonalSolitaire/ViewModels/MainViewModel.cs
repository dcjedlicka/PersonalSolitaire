using PersonalSolitaire.Navigation;

namespace PersonalSolitaire.ViewModels;

/// <summary>The main window's view model: it only hosts whichever screen is current.</summary>
public sealed class MainViewModel(Navigator navigator)
{
    public Navigator Navigator { get; } = navigator;
}
