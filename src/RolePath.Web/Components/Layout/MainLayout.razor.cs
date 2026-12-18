using Microsoft.AspNetCore.Components.Web;

namespace RolePath.Web.Components.Layout;

public partial class MainLayout
{
    private bool _drawerOpen = true;
    private bool _isDarkMode;

    private ErrorBoundary? _errorBoundary;

    protected override void OnParametersSet()
    {
        // The layout gets new parameters (a new Body) on every navigation.
        // Clear any caught error so the next page renders normally.
        _errorBoundary?.Recover();
    }

    private void DrawerToggle()
    {
        _drawerOpen = !_drawerOpen;
    }

    private void ToggleTheme()
    {
        _isDarkMode = !_isDarkMode;
    }
}