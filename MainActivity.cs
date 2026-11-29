using Android.Content;
using Android.Provider;

namespace Scorrimento;

[Activity(Label = "@string/app_name", MainLauncher = true)]
public class MainActivity : Activity
{
    private Android.Widget.Switch? _switch;
    private bool _syncing;   // evita che l'aggiornamento da codice scatti come se l'avessi toccato tu

    private Button? _btnSlow;
    private Button? _btnMedium;
    private Button? _btnFast;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_main);
        AutoScrollService.LoadSpeed(this);

        _switch = FindViewById<Android.Widget.Switch>(Resource.Id.panelSwitch);
        _switch!.CheckedChange += OnSwitchChanged;

        _btnSlow = FindViewById<Button>(Resource.Id.btnSlow);
        _btnMedium = FindViewById<Button>(Resource.Id.btnMedium);
        _btnFast = FindViewById<Button>(Resource.Id.btnFast);

        _btnSlow!.Click += (s, e) => SetSpeed(3000);
        _btnMedium!.Click += (s, e) => SetSpeed(2000);
        _btnFast!.Click += (s, e) => SetSpeed(1400);
        FindViewById<Button>(Resource.Id.btnApps)!.Click += (s, e) =>
        StartActivity(new Intent(this, typeof(AppListActivity)));
    }
    
    private void OnSwitchChanged(object? sender, CompoundButton.CheckedChangeEventArgs e)
    {
        if (_syncing) return;

        var svc = AutoScrollService.Instance;
        if (svc == null)
        {
            if (e.IsChecked)
            {
                Toast.MakeText(this, "Enable the service in Accessibility settings first", ToastLength.Long)?.Show();
                StartActivity(new Intent(Settings.ActionAccessibilitySettings));
            }
            SetSwitch(false);   // senza servizio non può essere attivo
            return;
        }

        svc.SetEnabled(e.IsChecked);
    }

    private void SetSwitch(bool on)
    {
        _syncing = true;
        _switch!.Checked = on;
        _syncing = false;
    }
    private void SetSpeed(long ms)
    {
        AutoScrollService.SaveSpeed(this, ms);
        UpdateSpeedUi();
    }

    private void UpdateSpeedUi()
    {
        long ms = AutoScrollService.SpeedMs;
        _btnSlow!.Alpha = ms == 3000 ? 1f : 0.45f;
        _btnMedium!.Alpha = ms == 2000 ? 1f : 0.45f;
        _btnFast!.Alpha = ms == 1400 ? 1f : 0.45f;
    }

    protected override void OnResume()
    {
        base.OnResume();
        UpdateUi();
    }

    private void UpdateUi()
    {
        SetSwitch(AutoScrollService.Instance?.IsEnabled ?? false);
        UpdateSpeedUi();
    }
}