using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace Ebandeli.Services;

// Intercepte la touche Windows : tapée seule, elle ouvre Ebandeli à la place du menu Démarrer.
internal sealed class HotkeyService : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly Action _toggle;
    // Le délégué est gardé en champ : sans cela, le ramasse-miettes le libérerait sous le crochet.
    private readonly Native.HookProc _proc;
    private readonly WinKeyState _state = new();
    private readonly Func<bool> _debugging;
    private IntPtr _hook;
    private bool _enabled;
    private int _dismissGen;

    // Le débogueur est consulté par une fonction, que les tests peuvent remplacer.
    public HotkeyService(Dispatcher dispatcher, Action toggle, Func<bool>? debugging = null)
    {
        _dispatcher = dispatcher;
        _toggle = toggle;
        _debugging = debugging ?? (() => Debugger.IsAttached);
        _proc = Hook;
    }

    public bool IsInstalled => _hook != IntPtr.Zero;

    public void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        if (enabled)
            Install();
        else
            Uninstall();
    }

    // Empêche Ebandeli de masquer le menu Démarrer de Windows quand l'utilisateur l'a demandé.
    public void CancelDismiss() => _dismissGen++;

    public void Dispose() => Uninstall();

    private void Install()
    {
        if (_hook != IntPtr.Zero)
            return;
        // Sous le débogueur, un point d'arrêt figerait le crochet, et avec lui le clavier et la souris de Windows.
        if (_debugging())
        {
            Log.Info("Débogueur attaché : la touche Windows n'est pas interceptée.");
            return;
        }
        var module = Process.GetCurrentProcess().MainModule?.ModuleName;
        _hook = Native.SetWindowsHookEx(Native.WhKeyboardLl, _proc, Native.GetModuleHandle(module), 0);
        if (_hook == IntPtr.Zero)
            Log.Info("Le crochet clavier n'a pas pu être posé. Code " + Marshal.GetLastWin32Error());
        else
            Log.Info("Touche Windows interceptée.");
    }

    private void Uninstall()
    {
        if (_hook == IntPtr.Zero)
            return;
        Native.UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
        _state.Reset();
    }

    private IntPtr Hook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && _enabled && _hook != IntPtr.Zero)
        {
            var info = Marshal.PtrToStructure<Native.KbDllHook>(lParam);
            var up = (info.flags & Native.LlkhfUp) != 0;
            var injected = (info.flags & Native.LlkhfInjected) != 0;
            var win = info.vkCode is Native.VkLwin or Native.VkRwin;

            if (_state.OnKey(win, up, injected, ModifiersDown()))
            {
                // Le relâchement avalé laisserait Windows croire la touche enfoncée : on le réinjecte,
                // précédé d'une touche neutre pour que Windows n'ouvre pas son propre menu Démarrer.
                Native.keybd_event(Native.VkMenuMask, 0, 0, UIntPtr.Zero);
                Native.keybd_event(Native.VkMenuMask, 0, Native.KeyeventfKeyup, UIntPtr.Zero);
                Native.keybd_event((byte)info.vkCode, 0, Native.KeyeventfKeyup | Native.KeyeventfExtendedKey, UIntPtr.Zero);
                var generation = ++_dismissGen;
                _dispatcher.BeginInvoke(_toggle);
                _dispatcher.BeginInvoke(() => DismissSoon(generation));
                return 1;
            }
        }

        return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static bool ModifiersDown() =>
        (Native.GetAsyncKeyState(Native.VkControl) & 0x8000) != 0
        || (Native.GetAsyncKeyState(Native.VkShift) & 0x8000) != 0
        || (Native.GetAsyncKeyState(Native.VkMenu) & 0x8000) != 0;

    // Si le menu Démarrer de Windows s'est ouvert malgré tout, on le masque, deux fois au besoin.
    private async void DismissSoon(int generation)
    {
        try
        {
            await Task.Delay(90).ConfigureAwait(true);
            if (generation != _dismissGen)
                return;
            DismissNativeStart();
            await Task.Delay(220).ConfigureAwait(true);
            if (generation != _dismissGen)
                return;
            DismissNativeStart();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
    }

    private static void DismissNativeStart()
    {
        Native.EnumWindows((hwnd, _) =>
        {
            try
            {
                if (!Native.IsWindowVisible(hwnd))
                    return true;
                Native.GetWindowThreadProcessId(hwnd, out var pid);
                string name;
                try
                {
                    name = Process.GetProcessById((int)pid).ProcessName;
                }
                catch
                {
                    return true;
                }
                if (!name.Equals("StartMenuExperienceHost", StringComparison.OrdinalIgnoreCase))
                    return true;

                var title = new StringBuilder(256);
                Native.GetWindowText(hwnd, title, title.Capacity);
                var text = title.ToString();
                if (text.Length == 0 || text is "Start" or "Démarrer" or "Démarrage" or "Recherche" or "Search")
                    Native.ShowWindow(hwnd, Native.SwHide);
            }
            catch
            {
                // Une fenêtre récalcitrante ne doit pas bloquer le reste.
            }
            return true;
        }, IntPtr.Zero);
    }
}
