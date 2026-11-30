using Microsoft.AspNetCore.Components.WebView.Maui;

namespace MeusJogos.Mobile;

/// <summary>Página única: um BlazorWebView com as telas da MeusJogos.Core.</summary>
public class MainPage : ContentPage
{
    public MainPage()
    {
        BackgroundColor = Color.FromArgb("#14161C");

        var webView = new BlazorWebView { HostPage = "wwwroot/index.html" };
        webView.RootComponents.Add(new RootComponent
        {
            Selector = "#app",
            ComponentType = typeof(MeusJogos.Components.Routes)
        });

        Content = webView;
    }
}
