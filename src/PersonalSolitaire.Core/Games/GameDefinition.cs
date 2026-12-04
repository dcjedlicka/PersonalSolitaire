namespace PersonalSolitaire.Core.Games;

/// <summary>Describes a solitaire variant for the menu.</summary>
/// <param name="Id">A stable identifier, used in settings and to pick the right view.</param>
/// <param name="Name">The display name.</param>
/// <param name="Description">A one- or two-sentence summary of how the game is played.</param>
public sealed record GameDefinition(string Id, string Name, string Description);
