using Microsoft.Extensions.Logging;

namespace ApexPost.Branch;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		HandlerCustomizations.Register(builder);

#if DEBUG
		builder.Logging.AddDebug();
#endif

		try
		{
			return builder.Build();
		}
		catch (System.Exception ex)
		{
			App.LogCrash(ex);
			throw;
		}
	}
}
