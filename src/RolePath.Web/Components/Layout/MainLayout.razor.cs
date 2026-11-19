namespace RolePath.Web.Components.Layout;

public partial class MainLayout
{
    private bool drawerOpen = true;
    private bool isDarkMode = false;
    private void DrawerToggle()
    {
        drawerOpen = !drawerOpen;
    }

    private void ToggleTheme()
    {
        isDarkMode = !isDarkMode;
    }
}