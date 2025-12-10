using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Wpf;

namespace hh_analysis_frontend;

public static class WebView2Helper
{
    public static readonly DependencyProperty HtmlProperty = DependencyProperty.RegisterAttached(
        "Html",
        typeof(string),
        typeof(WebView2Helper),
        new PropertyMetadata(string.Empty, OnHtmlChanged));

    public static string GetHtml(WebView2 browser) => (string)browser.GetValue(HtmlProperty);

    public static void SetHtml(WebView2 browser, string value) => browser.SetValue(HtmlProperty, value);

    private static async void OnHtmlChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs eventArgs)
    {
        if (dependencyObject is not WebView2 webView)
        {
            return;
        }

        var raw = eventArgs.NewValue as string ?? string.Empty;

        try
        {
            if (webView.CoreWebView2 == null)
            {
                await webView.EnsureCoreWebView2Async();
            }

            var wrapped = $@"
                <html>
                  <head>
                    <meta http-equiv=""Content-Type"" content=""text/html; charset=UTF-8"" />
                    <style>
                      body {{ margin: 4px; font-family: 'Segoe UI', sans-serif; font-size: 12px; }}
                    </style>
                  </head>
                  <body>
                    {raw}
                  </body>
                </html>";

            webView.NavigateToString(wrapped);
        }
        catch
        {
            // ignore navigation errors for individual cells
        }
    }
}

