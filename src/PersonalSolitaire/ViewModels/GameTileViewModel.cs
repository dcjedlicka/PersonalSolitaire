using CommunityToolkit.Mvvm.ComponentModel;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Navigation;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// One game on the menu. Each variant subclasses this to hold its own options
/// (shown by a DataTemplate in MenuView) and to create its game screen.
/// </summary>
public abstract class GameTileViewModel(GameDefinition definition) : ObservableObject
{
    public GameDefinition Definition { get; } = definition;

    public string Name => Definition.Name;

    public string Description => Definition.Description;

    /// <summary>A one-line summary of your results with the current options. Empty if not tracked.</summary>
    public virtual string StatisticsText => "";

    /// <summary>Creates the game screen using the options currently chosen on this tile.</summary>
    public abstract ObservableObject CreateGame(INavigator navigator);
}
