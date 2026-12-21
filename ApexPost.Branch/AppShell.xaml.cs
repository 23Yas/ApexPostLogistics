using ApexPost.Branch.Services;

namespace ApexPost.Branch;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        var session = App.Session.Current;
        if (session is not null)
        {
            UserNameText.Text = session.DisplayName;
            UserRoleText.Text = $"{session.Role} • {session.Email}";
            AvatarText.Text = session.DisplayName.Length > 0
                ? session.DisplayName[0].ToString().ToUpperInvariant()
                : "?";
        }
    }
}
