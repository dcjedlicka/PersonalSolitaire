namespace PersonalSolitaire.Services;

/// <summary>The app-wide services handed to the menu tiles and game screens.</summary>
public sealed record AppServices(SettingsService Settings, StatisticsService Statistics);
