using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace Scorrimento;

[Activity(Label = "App consentite")]
public class AppListActivity : Activity
{
    private AppAdapter? _adapter;
    private ListView? _list;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_apps);
        _list = FindViewById<ListView>(Resource.Id.appList);

        AutoScrollService.LoadAllowed(this);
        var allowed = AutoScrollService.AllowedPackages;
        var pm = PackageManager!;

        // caricamento in background: con molte app può richiedere un attimo
        Task.Run(() =>
        {
            var intent = new Intent(Intent.ActionMain);
            intent.AddCategory(Intent.CategoryLauncher);

#pragma warning disable CA1422
            var resolved = pm.QueryIntentActivities(intent, PackageInfoFlags.MatchAll);
#pragma warning restore CA1422

            var items = new List<AppItem>();
            var seen = new HashSet<string>();
            foreach (var ri in resolved)
            {
                var pkg = ri.ActivityInfo?.PackageName;
                if (pkg == null || pkg == PackageName || !seen.Add(pkg)) continue;

                items.Add(new AppItem
                {
                    Package = pkg,
                    Label = ri.LoadLabel(pm)?.ToString() ?? pkg,
                    Info = ri,
                    Checked = allowed.Contains(pkg)
                });
            }
            items = items.OrderBy(i => i.Label, StringComparer.CurrentCultureIgnoreCase).ToList();

            RunOnUiThread(() =>
            {
                _adapter = new AppAdapter(this, items, pm);
                _list!.Adapter = _adapter;
            });
        });

        _list!.ItemClick += (s, e) =>
        {
            if (_adapter == null) return;
            var item = _adapter[e.Position];
            item.Checked = !item.Checked;
            _adapter.NotifyDataSetChanged();
            SaveSelection();
        };
    }

    private void SaveSelection()
    {
        if (_adapter == null) return;
        AutoScrollService.SaveAllowed(this, _adapter.CheckedPackages());
    }
}

public class AppItem
{
    public string Package { get; set; } = "";
    public string Label { get; set; } = "";
    public ResolveInfo? Info { get; set; }
    public bool Checked { get; set; }
}

public class AppAdapter : BaseAdapter<AppItem>
{
    private readonly Activity _ctx;
    private readonly List<AppItem> _items;
    private readonly PackageManager _pm;

    public AppAdapter(Activity ctx, List<AppItem> items, PackageManager pm)
    {
        _ctx = ctx; _items = items; _pm = pm;
    }

    public override int Count => _items.Count;
    public override AppItem this[int position] => _items[position];
    public override long GetItemId(int position) => position;

    public IEnumerable<string> CheckedPackages() =>
        _items.Where(i => i.Checked).Select(i => i.Package);

    public override View GetView(int position, View? convertView, ViewGroup? parent)
    {
        var v = convertView ?? _ctx.LayoutInflater!.Inflate(Resource.Layout.item_app, parent, false)!;
        var item = _items[position];

        v.FindViewById<TextView>(Resource.Id.appName)!.Text = item.Label;
        v.FindViewById<CheckBox>(Resource.Id.appCheck)!.Checked = item.Checked;
        v.FindViewById<ImageView>(Resource.Id.appIcon)!
            .SetImageDrawable(item.Info?.LoadIcon(_pm));
        return v;
    }
}