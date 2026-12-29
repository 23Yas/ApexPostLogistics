using ApexPost.Branch.Services;

namespace ApexPost.Branch;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Week 9 URI routes (Part B). Flyout routes stay as ShellContent items.
        Routing.RegisterRoute("shipment-details", typeof(Views.ShipmentDetailsPage));
        Routing.RegisterRoute("shipment-edit", typeof(Views.ShipmentFormPage));
        Routing.RegisterRoute("scanner", typeof(Views.ScannerPage));
        Routing.RegisterRoute("intake", typeof(Views.IntakePage));
        Routing.RegisterRoute("dispatch-bag", typeof(Views.DispatchBagPage));
        Routing.RegisterRoute("bag-summary", typeof(Views.BagSummaryPage));
        Routing.RegisterRoute("label", typeof(Views.LabelPage));
        Routing.RegisterRoute("csv-import", typeof(Views.CsvImportPage));
        Routing.RegisterRoute("branch-finder", typeof(Views.BranchFinderPage));
        Routing.RegisterRoute("day-report", typeof(Views.DayReportPage));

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
