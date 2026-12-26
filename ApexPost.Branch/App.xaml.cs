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
    public static IntakeStore Intake { get; } = new();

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

        ApplySavedTheme();
    }

    private const string ThemePreferenceKey = "AppThemeMode";
    private ResourceDictionary? _themeDictionary;

    /// "System" | "Light" | "Dark" - persisted via Preferences.
    public static string ThemeMode
    {
        get => Preferences.Get(ThemePreferenceKey, "System");
        private set => Preferences.Set(ThemePreferenceKey, value);
    }

    /// <summary>Switches light/dark and remembers the choice (System follows the device).</summary>
    public static void ApplyTheme(string mode)
    {
        if (Current is App app)
        {
            app.ApplyThemeCore(mode);
        }
    }

    private void ApplySavedTheme() => ApplyThemeCore(ThemeMode);

    private void ApplyThemeCore(string mode)
    {
        ThemeMode = mode;

        var effective = mode == "System"
            ? (RequestedTheme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light)
            : (mode == "Dark" ? AppTheme.Dark : AppTheme.Light);
        UserAppTheme = mode == "System" ? AppTheme.Unspecified : effective;

        var source = effective == AppTheme.Dark
            ? "Resources/Styles/DarkTheme.xaml"
            : "Resources/Styles/LightTheme.xaml";
        var dict = new ResourceDictionary { Source = new Uri(source, UriKind.Relative) };

        if (_themeDictionary is not null)
        {
            Resources.MergedDictionaries.Remove(_themeDictionary);
        }
        Resources.MergedDictionaries.Add(dict);
        _themeDictionary = dict;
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
