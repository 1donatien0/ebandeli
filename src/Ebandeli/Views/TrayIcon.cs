using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Ebandeli.Views;

// L'icône d'Ebandeli près de l'horloge : un clic ouvre le menu, le clic droit propose les réglages.
internal sealed class TrayIcon : IDisposable
{
    private readonly ILauncherHost _host;
    private readonly Forms.NotifyIcon _notify;
    private readonly Drawing.Icon _icon;

    // open : ouvre le menu principal ; toggle : l'ouvre ou le referme.
    public TrayIcon(ILauncherHost host, Action open, Action toggle)
    {
        _host = host;
        _icon = Draw(32);

        OpenItem = Item("Ouvrir Ebandeli", open);
        InterceptItem = Item("Intercepter la touche Windows", ToggleIntercept);
        StartupItem = Item("Lancer avec Windows", ToggleStartup);
        RefreshItem = Item("Actualiser les programmes", () => _ = _host.RescanAsync());
        QuitItem = Item("Quitter Ebandeli", _host.Quit);

        Menu = new Forms.ContextMenuStrip();
        Menu.Items.AddRange([OpenItem, new Forms.ToolStripSeparator(), InterceptItem, StartupItem, new Forms.ToolStripSeparator(), RefreshItem, QuitItem]);
        // Les coches sont relues à chaque ouverture : elles suivent les réglages du menu principal.
        Menu.Opening += (_, _) => Sync();

        _notify = new Forms.NotifyIcon { Icon = _icon, Text = "Ebandeli", ContextMenuStrip = Menu };
        _notify.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                toggle();
        };
    }

    internal Forms.ContextMenuStrip Menu { get; }
    internal Forms.ToolStripMenuItem OpenItem { get; }
    internal Forms.ToolStripMenuItem InterceptItem { get; }
    internal Forms.ToolStripMenuItem StartupItem { get; }
    internal Forms.ToolStripMenuItem RefreshItem { get; }
    internal Forms.ToolStripMenuItem QuitItem { get; }

    public bool IsVisible => _notify.Visible;

    public void Show() => _notify.Visible = true;

    internal void Sync()
    {
        InterceptItem.Checked = _host.Settings.InterceptWindowsKey;
        StartupItem.Checked = _host.Settings.LaunchAtStartup;
    }

    public void Dispose()
    {
        _notify.Visible = false;
        _notify.Dispose();
        Menu.Dispose();
        _icon.Dispose();
    }

    // Le croissant cuivré de la pastille, dessiné à la taille demandée.
    internal static Drawing.Icon Draw(int size)
    {
        using var bitmap = new Drawing.Bitmap(size, size, Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var graphics = Drawing.Graphics.FromImage(bitmap))
        {
            var k = size / 32f;
            graphics.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.Clear(Drawing.Color.Transparent);
            using var copper = new Drawing.SolidBrush(Drawing.Color.FromArgb(235, 231, 176, 122));
            graphics.FillEllipse(copper, 3 * k, 3 * k, 26 * k, 26 * k);
            graphics.CompositingMode = Drawing.Drawing2D.CompositingMode.SourceCopy;
            using var clear = new Drawing.SolidBrush(Drawing.Color.Transparent);
            graphics.FillEllipse(clear, 12 * k, 2 * k, 20 * k, 20 * k);
            graphics.CompositingMode = Drawing.Drawing2D.CompositingMode.SourceOver;
            using var pen = new Drawing.Pen(Drawing.Color.FromArgb(230, 243, 208, 160), 1.6f * k);
            graphics.DrawEllipse(pen, 3 * k, 3 * k, 26 * k, 26 * k);
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Drawing.Icon.FromHandle(handle);
            return (Drawing.Icon)temporary.Clone();
        }
        finally
        {
            Native.DestroyIcon(handle);
        }
    }

    private static Forms.ToolStripMenuItem Item(string text, Action click)
    {
        var item = new Forms.ToolStripMenuItem(text);
        item.Click += (_, _) => click();
        return item;
    }

    private void ToggleIntercept()
    {
        var next = !_host.Settings.InterceptWindowsKey;
        _host.Settings.InterceptWindowsKey = next;
        _host.Hotkeys.SetEnabled(next);
        Sync();
    }

    // Comme dans le menu principal, le réglage n'est retenu que si le raccourci a pu être créé ou retiré.
    private void ToggleStartup()
    {
        var next = !_host.Settings.LaunchAtStartup;
        try
        {
            Actions.SetStartup(next);
            _host.Settings.LaunchAtStartup = next;
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
        Sync();
    }
}
