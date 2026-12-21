using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.Views;
using ApexPostClient = ApexPost.Client.Client;

namespace ApexPost.Branch;

public partial class App : Application
{
    /// <summary>Week 8 switch: true = live ApexPost API, false = in-memory (Week 7).</summary>
    private const bool UseLiveApi = true;

    public static IShipmentDataService DataService { get; private set; } = null!;
    public static IAuthService AuthService { get; private set; } = null!;
    public static SessionService Session { get; private set; } = null!;

    public App()
    {
        InitializeComponent();

        var client = new ApexPostClient(new HttpClient());
        if (UseLiveApi)
        {
            client.BaseUrl = ApiBaseAddress.Current;
        }

        Session = new SessionService(client);

        // One-line service creation: pages and ViewModels never change between
        // the in-memory (Week 7) and API (Week 8) implementations.
        DataService = UseLiveApi
            ? new ApiShipmentDataService(client, Session)
            : new InMemoryShipmentDataService();
        AuthService = UseLiveApi
            ? new ApiAuthService(client)
            : new InMemoryAuthService();

        Session.SessionChanged += (_, _) => ShowRootForSession();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        try
        {
            return new Window(CreateSignInPage());
        }
        catch (Exception ex)
        {
            LogCrash(ex);
            throw;
        }
    }

    internal static void LogCrash(Exception ex)
    {
        try
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "apexpost-crash.log"), ex.ToString());
        }
        catch
        {
        }
    }

    private Page CreateSignInPage()
        => new SignInPage(new ViewModels.SignInViewModel(AuthService, Session));

    private void ShowRootForSession()
    {
        var page = Session.Current is not null ? (Page)new AppShell() : CreateSignInPage();
        if (Windows.Count > 0)
        {
            Windows[0].Page = page;
        }
    }
}
