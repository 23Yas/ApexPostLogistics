using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.UseBarcodeReader()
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
