using Microsoft.Maui;
using Microsoft.Maui.Hosting;

namespace ApexPost.Branch;

/// <summary>
/// Handler customisations via the handler mapper (AppendToMapping /
/// ModifyMapping). Platform code is guarded with #if so each mapping only
/// compiles for its target.
/// </summary>
public static class HandlerCustomizations
{
    public static void Register(MauiAppBuilder builder)
    {
        builder.ConfigureMauiHandlers(handlers =>
        {
#if ANDROID
            // 1. Remove the Android Entry underline and give it a comfortable
            //    touch height, matching the flat field style used on Windows.
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(
                "ApexPostFlatEntry",
                (handler, view) =>
                {
                    if (handler.PlatformView is Android.Widget.EditText editText)
                    {
                        editText.BackgroundTintList = new Android.Content.Res.ColorStateList(
                            [new int[0]], [Android.Graphics.Color.Transparent]);
                        editText.SetPadding(editText.PaddingLeft, 24, editText.PaddingRight, 24);
                    }
                });
#endif

#if WINDOWS
            // 2. Windows Button: consistent corner radius, padding and height so
            //    buttons match the MAUI styles instead of the WinUI defaults.
            Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping(
                "ApexPostStyledButton",
                (handler, view) =>
                {
                    if (handler.PlatformView is Microsoft.UI.Xaml.Controls.Button button)
                    {
                        button.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(8);
                        button.MinHeight = 44;
                        button.Padding = new Microsoft.UI.Xaml.Thickness(16, 10, 16, 10);
                    }
                });
#endif

#if ANDROID
            // 3. Week 9: Picker used by intake condition + settings theme -
            //    remove the default underline tint and pad for touch.
            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping(
                "ApexPostFlatPicker",
                (handler, view) =>
                {
                    if (handler.PlatformView is Microsoft.Maui.Platform.MauiPicker picker)
                    {
                        picker.BackgroundTintList = new Android.Content.Res.ColorStateList(
                            [new int[0]], [Android.Graphics.Color.Transparent]);
                    }
                });
#endif
        });
    }
}
