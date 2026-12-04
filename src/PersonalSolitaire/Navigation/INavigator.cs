using CommunityToolkit.Mvvm.ComponentModel;

namespace PersonalSolitaire.Navigation;

/// <summary>
/// Switches which screen the main window shows. Screens are view models; App.xaml maps each
/// view model type to its view. (Named Navigator to avoid WPF's own NavigationService.)
/// </summary>
public interface INavigator
{
    ObservableObject? CurrentViewModel { get; }

    void NavigateTo(ObservableObject viewModel);

    void ShowMenu();
}
