using System;
using System.Linq;
using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Hardware.Display;
using Android.OS;
using Android.Views;
using Android.Widget;
using Microsoft.Maui.ApplicationModel;
using SkiaSharp;
using AColor = Android.Graphics.Color;
using AView = Android.Views.View;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Pantalla secundaria de la AYN Thor (inferior, 1080x1240): muestra el Pokémon seleccionado
    /// (sprite grande + set Showdown + legalidad) y la leyenda de controles de la página actual.
    /// Usa la API Presentation de Android; si no hay segunda pantalla, no hace nada.
    /// </summary>
    public static class CompanionScreen
    {
        private static Activity _activity;
        private static CompanionPresentation _presentation;

        private static string _title = "PKHeX Thor";
        private static byte[] _spritePng;
        private static string _body = string.Empty;
        private static string _help = string.Empty;

        public static bool IsActive => _presentation != null;

        public static void Attach(Activity activity)
        {
            _activity = activity;
            Refresh();
        }

        public static void Detach()
        {
            try { _presentation?.Dismiss(); }
            catch (Exception) { /* display ya desconectado */ }
            _presentation = null;
        }

        /// <summary> Aplica el ajuste "usar pantalla inferior". </summary>
        public static void Refresh()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (!AppSettings.UseSecondScreen)
                {
                    Detach();
                    return;
                }
                TryShow();
                _presentation?.Render(_title, _spritePng, _body, _help);
            });
        }

        public static void ShowPokemon(string title, SKBitmap sprite, string body)
        {
            _title = title;
            _body = body ?? string.Empty;
            _spritePng = Encode(sprite);
            Push();
        }

        public static void ShowText(string title, string body)
        {
            _title = title;
            _body = body ?? string.Empty;
            _spritePng = null;
            Push();
        }

        public static void SetHelp(string help)
        {
            _help = help ?? string.Empty;
            Push();
        }

        private static void Push()
        {
            if (_presentation == null)
                return;
            MainThread.BeginInvokeOnMainThread(() => _presentation?.Render(_title, _spritePng, _body, _help));
        }

        private static byte[] Encode(SKBitmap sprite)
        {
            if (sprite == null)
                return null;
            try
            {
                var big = PKHeX.Drawing.ImageUtil.ScaleNearest(sprite, 4);
                using var image = SKImage.FromBitmap(big);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                return data.ToArray();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void TryShow()
        {
            if (_activity == null || _presentation != null)
                return;
            try
            {
                if (_activity.GetSystemService(Context.DisplayService) is not DisplayManager dm)
                    return;

                int current = Build.VERSION.SdkInt >= BuildVersionCodes.R
                    ? _activity.Display?.DisplayId ?? Display.DefaultDisplay
                    : Display.DefaultDisplay;

                var target = dm.GetDisplays(DisplayManager.DisplayCategoryPresentation)?.FirstOrDefault(d => d.DisplayId != current)
                             ?? dm.GetDisplays()?.FirstOrDefault(d => d.DisplayId != current && ((int)d.Flags & (int)DisplayFlags.Private) == 0);
                if (target == null)
                    return;

                _presentation = new CompanionPresentation(_activity, target);
                _presentation.DismissEvent += (_, _) => _presentation = null;
                _presentation.Show();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CompanionScreen: {ex}");
                _presentation = null;
            }
        }

        private sealed class CompanionPresentation : Presentation
        {
            private TextView _header;
            private ImageView _sprite;
            private TextView _body;
            private TextView _help;

            public CompanionPresentation(Context context, Display display) : base(context, display) { }

            protected override void OnCreate(Bundle savedInstanceState)
            {
                base.OnCreate(savedInstanceState);
                var ctx = Context;
                int Dp(float v) => (int)(v * ctx.Resources.DisplayMetrics.Density);

                var root = new LinearLayout(ctx) { Orientation = Orientation.Vertical };
                root.SetBackgroundColor(AColor.Black);
                root.SetPadding(Dp(16), Dp(16), Dp(16), Dp(12));

                _header = new TextView(ctx) { TextSize = 22 };
                _header.SetTextColor(AColor.ParseColor("#FF4655"));
                _header.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
                root.AddView(_header);

                _sprite = new ImageView(ctx);
                _sprite.SetScaleType(ImageView.ScaleType.FitCenter);
                root.AddView(_sprite, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(150)));

                var scroll = new ScrollView(ctx);
                _body = new TextView(ctx) { TextSize = 15 };
                _body.SetTextColor(AColor.ParseColor("#E6E6E6"));
                _body.SetTypeface(Typeface.Monospace, TypefaceStyle.Normal);
                scroll.AddView(_body);
                root.AddView(scroll, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f));

                var line = new AView(ctx);
                line.SetBackgroundColor(AColor.ParseColor("#333333"));
                root.AddView(line, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(1)));

                _help = new TextView(ctx) { TextSize = 13 };
                _help.SetTextColor(AColor.ParseColor("#9A9A9A"));
                _help.SetPadding(0, Dp(8), 0, 0);
                root.AddView(_help);

                SetContentView(root);
                Render(_title, _spritePng, CompanionScreen._body, CompanionScreen._help);
            }

            public void Render(string title, byte[] png, string body, string help)
            {
                if (_header == null)
                    return;
                _header.Text = title;
                _body.Text = body;
                _help.Text = help;
                if (png == null)
                {
                    _sprite.SetImageBitmap(null);
                    _sprite.Visibility = ViewStates.Gone;
                }
                else
                {
                    var bmp = BitmapFactory.DecodeByteArray(png, 0, png.Length);
                    var drawable = new Android.Graphics.Drawables.BitmapDrawable(Context.Resources, bmp);
                    drawable.Paint.FilterBitmap = false; // pixel art nítido
                    _sprite.SetImageDrawable(drawable);
                    _sprite.Visibility = ViewStates.Visible;
                }
            }
        }
    }
}
