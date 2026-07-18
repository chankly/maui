using Android.App;
using Android.Content;
using Android.Content.PM;

namespace HSoft.Boardgame.Mobile.Platforms.Android
{
    [Activity(NoHistory = true, Exported = true)]
    [IntentFilter(new[] { Intent.ActionView },
                  Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
                  DataScheme = "com.hsoft.boardgame", DataHost ="auth-callback")] // Reemplaza con tu esquema
    public class WebAuthenticationCallbackActivity : WebAuthenticatorCallbackActivity
    {
    }
}
