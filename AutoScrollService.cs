using Android.AccessibilityServices;
using Android.App;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Android.Views.Accessibility;
using Android.OS;
using Android.Widget;
using Android.Provider;


namespace Scorrimento;

[Service(
    Name = "com.companyname.Scorrimento.AutoScrollService",
    Permission = "android.permission.BIND_ACCESSIBILITY_SERVICE",
    Exported = true)]
[IntentFilter(new[] { "android.accessibilityservice.AccessibilityService" })]
[MetaData("android.accessibilityservice", Resource = "@xml/accessibility_service_config")]
public class AutoScrollService : AccessibilityService
{
    public static AutoScrollService? Instance { get; private set; }
    private Java.Lang.IRunnable? _checkRunnable;
    private const double TopFraction = 0.40;
    private const double BottomFraction = 0.65;
    private const long DurationMs = 2000;
    private long _lastDispatch;     // quando abbiamo inviato l'ultimo gesto
    private long _touchStopAt;      // quando l'utente ci ha fermato toccando lo schermo
    private long _lastCompleted;
    private const long IgnoreAfterDispatchMs = 500;
    private Handler? _h;
    private Java.Lang.IRunnable? _nextRunnable;
    private int _seq;
    private int _retries;
    private const string PrefsName = "scorrimento_prefs";
    private const string KeySpeed = "speed_ms";
    private static long _speedMs = 2000;
    private int _screenH;
    private const long StrokeMs = 800;   // durata di ogni tratto

    public static long SpeedMs
    {
        get => _speedMs;
        set => _speedMs = value;
    }

    public static void LoadSpeed(Android.Content.Context ctx)
    {
        var prefs = ctx.GetSharedPreferences(PrefsName, Android.Content.FileCreationMode.Private);
        _speedMs = prefs!.GetLong(KeySpeed, 2000);
    }

    public static void SaveSpeed(Android.Content.Context ctx, long ms)
    {
        _speedMs = ms;
        var editor = ctx.GetSharedPreferences(PrefsName, Android.Content.FileCreationMode.Private)!.Edit();
        editor!.PutLong(KeySpeed, ms);
        editor.Apply();
    }

    // stato scroll
    private bool _active;
    private bool _down = true;
    private int _x, _yStart, _yEnd;
    private long _durationMs;
    private ScrollCallback? _callback;

    // overlay
    private IWindowManager? _wm;
    private Android.Views.View? _overlay;
    private WindowManagerLayoutParams? _lp;
    private Button? _btnUp;
    private Button? _btnDown;
    private Android.Views.View? _watcher;
    private Android.Views.View? _handleView;

    public bool IsScrolling => _active;
    public bool IsOverlayVisible => _overlay != null;

    // pacchetti in cui il pannello deve comparire
    private static readonly string[] DefaultPackages =
    {
    "com.android.chrome",
    "com.sec.android.app.sbrowser",
    "org.mozilla.firefox"
};

    private const string KeyAllowed = "allowed_packages";

    public static HashSet<string> AllowedPackages { get; private set; } = new(DefaultPackages);

    public static void LoadAllowed(Android.Content.Context ctx)
    {
        var prefs = ctx.GetSharedPreferences(PrefsName, Android.Content.FileCreationMode.Private)!;
        var saved = prefs.GetStringSet(KeyAllowed, null);
        AllowedPackages = saved != null
            ? new HashSet<string>(saved)
            : new HashSet<string>(DefaultPackages);   // primo avvio: valori predefiniti
    }

    public static void SaveAllowed(Android.Content.Context ctx, IEnumerable<string> packages)
    {
        AllowedPackages = new HashSet<string>(packages);
        var editor = ctx.GetSharedPreferences(PrefsName, Android.Content.FileCreationMode.Private)!.Edit()!;
        editor.PutStringSet(KeyAllowed, AllowedPackages.ToList());
        editor.Apply();

        Instance?.Evaluate();   // il pannello compare/sparisce subito se serve
    }

    private bool _enabled = true;
    private const string KeyEnabled = "panel_enabled";
    private string? _currentPkg;

    public bool IsEnabled => _enabled;

    protected override void OnServiceConnected()
    {
        base.OnServiceConnected();
        Instance = this;
        LoadSpeed(this);
        LoadAllowed(this);
        _enabled = GetSharedPreferences(PrefsName, Android.Content.FileCreationMode.Private)!.GetBoolean(KeyEnabled, true);
        _h = new Handler(Looper.MainLooper!);
        _checkRunnable = new Java.Lang.Runnable(CheckForeground);
        _nextRunnable = new Java.Lang.Runnable(NextStep);
    }

    public override void OnAccessibilityEvent(AccessibilityEvent? e)
    {
        if (e == null) return;
        if (e.EventType != EventTypes.WindowStateChanged &&
            e.EventType != EventTypes.WindowsChanged) return;

        // piccolo ritardo: lasciamo assestare la finestra, poi controlliamo chi è attivo
        _h?.RemoveCallbacks(_checkRunnable!);
        _h?.PostDelayed(_checkRunnable!, 250);
    }

    private void CheckForeground()
    {
        var pkg = RootInActiveWindow?.PackageName?.ToString();
        if (string.IsNullOrEmpty(pkg)) return;   // non sappiamo: lasciamo lo stato com'è

        // finestre che non sono "l'app in uso": ignora e mantieni lo stato precedente
        if (pkg == PackageName || pkg == "com.android.systemui" || pkg == DefaultImePackage()) return;

        if (pkg != _currentPkg)
            Log.Debug("AutoScroll", $"App in primo piano: {pkg}");

        _currentPkg = pkg;
        Evaluate();   // ricontrolla sempre, anche se il pacchetto è lo stesso
    }
    public override void OnInterrupt() { }

    public override bool OnUnbind(Android.Content.Intent? intent)
    {
        RemoveOverlay();
        Instance = null;
        return base.OnUnbind(intent);
    }

    public override void OnDestroy()
    {
        RemoveOverlay();
        Instance = null;
        base.OnDestroy();
    }

    // ---------- SCROLL ----------

    private class ScrollCallback : GestureResultCallback
    {
        private readonly AutoScrollService _svc;
        private readonly int _seq;
        public ScrollCallback(AutoScrollService svc, int seq) { _svc = svc; _seq = seq; }

        public override void OnCompleted(GestureDescription? g)
        {
            base.OnCompleted(g);
            _svc.OnStepCompleted(_seq);
        }

        public override void OnCancelled(GestureDescription? g)
        {
            base.OnCancelled(g);
            _svc.OnStepCancelled(_seq);
        }
    }

    public void StartScroll(bool down)
    {
        var m = Resources!.DisplayMetrics!;
        _screenH = m.HeightPixels;
        int top = (int)(m.HeightPixels * TopFraction);
        int bottom = (int)(m.HeightPixels * BottomFraction);

        _down = down;
        _x = m.WidthPixels / 2;
        _yStart = down ? bottom : top;
        _yEnd = down ? top : bottom;
        _durationMs = DurationMs;
        _retries = 0;
        _active = true;
        UpdateOverlayUi();

        // piccolo ritardo: il tocco sul pulsante deve essere finito
        _h!.PostDelayed(_nextRunnable!, 300);
    }

    public void StopScroll(bool cancelInFlight = true)
    {
        bool wasActive = _active;
        _active = false;
        _seq++;
        _h?.RemoveCallbacks(_nextRunnable!);
        UpdateOverlayUi();

        if (wasActive && cancelInFlight) CancelInFlight();
    }

    private void CancelInFlight()
    {
        if (_handleView == null) return;

        // posizione reale della maniglia sullo schermo (tiene conto di notch e barre)
        var loc = new int[2];
        _handleView.GetLocationOnScreen(loc);
        int px = loc[0] + _handleView.Width / 2;
        int py = loc[1] + _handleView.Height / 2;

        var path = new Android.Graphics.Path();
        path.MoveTo(px, py);

        var stroke = new GestureDescription.StrokeDescription(path, 0, 1);
        var gesture = new GestureDescription.Builder().AddStroke(stroke).Build();
        DispatchGesture(gesture, null, null);
    }

    private void NextStep()
    {
        if (!_active) return;
        _durationMs = SpeedMs;
        int a = (int)(_screenH * TopFraction);
        int b = (int)(_screenH * BottomFraction);
        _yStart = _down ? b : a;
        _yEnd = _down ? a : b;
        var path = new Android.Graphics.Path();
        path.MoveTo(_x, _yStart);
        path.LineTo(_x, _yEnd);

        var stroke = new GestureDescription.StrokeDescription(path, 0, _durationMs);
        var gesture = new GestureDescription.Builder().AddStroke(stroke).Build();

        _seq++;
        _lastDispatch = SystemClock.ElapsedRealtime();
        bool ok = DispatchGesture(gesture, new ScrollCallback(this, _seq), null);
        if (!ok)
        {
            Android.Util.Log.Debug("AutoScroll", "DispatchGesture ha restituito false");
            StopScroll();
        }
    }

    private void OnStepCompleted(int seq)
    {
        if (seq != _seq) return;                  // callback vecchio
        _retries = 0;
        NextStep();
    }

    private void OnStepCancelled(int seq)
    {
        if (seq != _seq) return;
        long elapsed = SystemClock.ElapsedRealtime() - _lastDispatch;
        Android.Util.Log.Debug("AutoScroll", $"Gesto annullato dopo {elapsed} ms (tentativo {_retries})");

        if (elapsed < 400 && _retries < 3)
        {
            _retries++;
            _h!.PostDelayed(_nextRunnable!, 300);  // annullamento immediato: riprova
        }
        else
        {
            StopScroll();                          // annullato a metà tratto: ci siamo fermati
        }
    }

    // ---------- OVERLAY ----------

    private int Dp(float v) =>
        (int)TypedValue.ApplyDimension(ComplexUnitType.Dip, v, Resources!.DisplayMetrics);

    private void CreateOverlay()
    {
        if (_overlay != null) return;

        _wm = GetSystemService(WindowService).JavaCast<IWindowManager>();
        _overlay = LayoutInflater.From(this)!.Inflate(Resource.Layout.overlay_panel, null)!;

        _btnUp = _overlay.FindViewById<Button>(Resource.Id.ovBtnUp);
        _btnDown = _overlay.FindViewById<Button>(Resource.Id.ovBtnDown);
        var handle = _overlay.FindViewById<TextView>(Resource.Id.dragHandle)!;
        _handleView = handle;

        var m = Resources!.DisplayMetrics!;
        _lp = new WindowManagerLayoutParams(
            ViewGroup.LayoutParams.WrapContent,
            ViewGroup.LayoutParams.WrapContent,
            WindowManagerTypes.AccessibilityOverlay,
            WindowManagerFlags.NotFocusable,
            Android.Graphics.Format.Translucent)
        {
            Gravity = GravityFlags.Top | GravityFlags.Start,
            X = m.WidthPixels - Dp(80),      // vicino al bordo destro
            Y = m.HeightPixels / 3
        };

        MakeDraggable(_btnUp!, () => OnOverlayButton(false));
        MakeDraggable(_btnDown!, () => OnOverlayButton(true));
        MakeDraggable(handle, () => { });   // la striscia vuota si può trascinare, ma non fa nulla al tocco

        _wm!.AddView(_overlay, _lp);
        _watcher = new Android.Views.View(this);
        var wlp = new WindowManagerLayoutParams(
            1, 1,
            WindowManagerTypes.AccessibilityOverlay,
            WindowManagerFlags.NotFocusable | WindowManagerFlags.NotTouchModal | WindowManagerFlags.WatchOutsideTouch,
            Android.Graphics.Format.Translucent)
        {
            Gravity = GravityFlags.Top | GravityFlags.Start,
            X = 0,
            Y = 0
        };
        _watcher.Touch += (s, e) =>
        {
            if (e.Event?.Action == MotionEventActions.Outside) OnOutsideTouch();
            e.Handled = false;
        };
        _wm.AddView(_watcher, wlp);
        UpdateOverlayUi();
    }

    public void SetEnabled(bool on)
    {
        _enabled = on;
        var editor = GetSharedPreferences(PrefsName, Android.Content.FileCreationMode.Private)!.Edit()!;
        editor.PutBoolean(KeyEnabled, on);
        editor.Apply();
        Evaluate();
    }

    private void Evaluate()
    {
        bool should = _enabled && _currentPkg != null && AllowedPackages.Contains(_currentPkg);
        if (should && _overlay == null) CreateOverlay();
        else if (!should && _overlay != null) RemoveOverlay();
    }

    private void RemoveOverlay()
    {
        bool wasActive = _active;
        StopScroll();   // se stava scorrendo, il tocco di cancellazione cade ancora sulla maniglia

        var ov = _overlay;
        var w = _watcher;
        _overlay = null;
        _handleView = null;
        _watcher = null;

        // rimozione leggermente ritardata, così il tocco di cancellazione arriva prima
        _h?.PostDelayed(new Java.Lang.Runnable(() =>
        {
            try { if (ov != null) _wm?.RemoveView(ov); } catch { }
            try { if (w != null) _wm?.RemoveView(w); } catch { }
        }), wasActive ? 150 : 0);
    }

    private string? DefaultImePackage()
    {
        var s = Settings.Secure.GetString(ContentResolver, "default_input_method");
        return s?.Split('/')[0];
    }

    private void OnOverlayButton(bool down)
    {
        // se un tocco ci ha appena fermato, questo click fa parte dello stesso tocco
        if (SystemClock.ElapsedRealtime() - _touchStopAt < 700) return;

        if (_active) StopScroll();
        else StartScroll(down);
    }

    private void UpdateOverlayUi()
    {
        if (_btnUp == null || _btnDown == null) return;
        _btnUp.Text = _active && !_down ? "■" : "▲";
        _btnDown.Text = _active && _down ? "■" : "▼";
    }
    private void OnOutsideTouch()
    {
        if (!_active) return;

        long now = SystemClock.ElapsedRealtime();
        long sinceDispatch = now - _lastDispatch;
        Android.Util.Log.Debug("AutoScroll", $"Tocco esterno, {sinceDispatch} ms dall'ultimo dispatch, stop={sinceDispatch >= 120}");

        if (sinceDispatch < 120) return;

        _touchStopAt = now;
        StopScroll(false);   // niente tocco di cancellazione: non deve disturbare il tuo swipe
    }

    private void MakeDraggable(Android.Views.View v, System.Action onTap)
    {
        int slop = ViewConfiguration.Get(this)!.ScaledTouchSlop;
        int startX = 0, startY = 0;
        float touchX = 0, touchY = 0;
        bool dragging = false;

        v.Touch += (s, e) =>
        {
            var ev = e.Event!;
            switch (ev.Action)
            {
                case MotionEventActions.Down:
                    startX = _lp!.X; startY = _lp.Y;
                    touchX = ev.RawX; touchY = ev.RawY;
                    dragging = false;
                    v.Pressed = true;
                    break;

                case MotionEventActions.Move:
                    float dx = ev.RawX - touchX;
                    float dy = ev.RawY - touchY;
                    if (!dragging && (Math.Abs(dx) > slop || Math.Abs(dy) > slop))
                    {
                        dragging = true;
                        v.Pressed = false;
                    }
                    if (dragging)
                    {
                        _lp!.X = startX + (int)dx;
                        _lp.Y = startY + (int)dy;
                        _wm!.UpdateViewLayout(_overlay, _lp);
                    }
                    break;

                case MotionEventActions.Up:
                    v.Pressed = false;
                    if (!dragging) onTap();
                    break;

                case MotionEventActions.Cancel:
                    v.Pressed = false;
                    break;
            }
            e.Handled = true;
        };
    }
}