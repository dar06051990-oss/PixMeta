using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PixMeta.Services;

internal static class ExplorerImageOrder
{
    public static List<string>? TryGet(string selectedPath, HashSet<string> extensions)
    {
        if (!OperatingSystem.IsWindows()) return null;
        try { return ReadWindowsView(selectedPath, extensions); }
        catch { return null; }
    }

    public static List<string> Fallback(string directory, HashSet<string> extensions)
    {
        var paths = Directory.EnumerateFiles(directory)
            .Where(p => extensions.Contains(Path.GetExtension(p))).ToList();
        paths.Sort((a, b) => {
            int c = OperatingSystem.IsWindows()
                ? StrCmpLogicalW(Path.GetFileName(a), Path.GetFileName(b))
                : StringComparer.OrdinalIgnoreCase.Compare(a, b);
            return c != 0 ? c : StringComparer.OrdinalIgnoreCase.Compare(a, b);
        });
        return paths;
    }

    [SupportedOSPlatform("windows")]
    private static List<string>? ReadWindowsView(string selectedPath, HashSet<string> extensions)
    {
        string selected = Path.GetFullPath(selectedPath);
        string directory = Path.GetDirectoryName(selected)!;
        IntPtr foreground = GetForegroundWindow();
        var type = Type.GetTypeFromProgID("Shell.Application");
        if (type is null) return null;
        object? shell = null, windows = null;
        List<string>? best = null;
        int bestScore = -1;
        try
        {
            shell = Activator.CreateInstance(type);
            if (shell is null) return null;
            windows = ((dynamic)shell).Windows();
            if (windows is null) return null;
            int count = (int)((dynamic)windows).Count;
            for (int i = 0; i < count; i++)
            {
                object? window = null, document = null, browserObject = null, viewObject = null, arrayObject = null, selectionObject = null;
                try
                {
                    window = ((dynamic)windows).Item(i);
                    if (window is null) continue;
                    dynamic w = window;
                    document = w.Document;
                    if (document is null) continue;
                    dynamic doc = document;
                    string folder = (string)doc.Folder.Self.Path;
                    if (!SamePath(folder, directory)) continue;
                    int score = 0;
                    try
                    {
                        if (new IntPtr(Convert.ToInt64(w.HWND)) == foreground) score += 4;
                        selectionObject = doc.SelectedItems();
                        dynamic selection = selectionObject!;
                        int n = (int)selection.Count;
                        for (int j = 0; j < n; j++)
                        {
                            object? selectedItem = null;
                            try {
                                selectedItem = selection.Item(j);
                                if (selectedItem != null && SamePath((string)((dynamic)selectedItem).Path, selected)) { score += 2; break; }
                            } finally { Release(selectedItem); }
                        }
                    }
                    catch { }

                    var provider = (INativeServiceProvider)window;
                    Guid service = new("4C96BE40-915C-11CF-99D3-00AA004AE837");
                    Guid browserId = typeof(IShellBrowser).GUID;
                    if (provider.QueryService(ref service, ref browserId, out browserObject) < 0 || browserObject is null) continue;
                    var browser = (IShellBrowser)browserObject;
                    if (browser.QueryActiveShellView(out viewObject) < 0 || viewObject is null) continue;
                    var view = (IFolderView)viewObject;
                    Guid arrayId = typeof(IShellItemArray).GUID;
                    const uint SVGIO_ALLVIEW = 2;
                    const uint SVGIO_FLAG_VIEWORDER = 0x80000000;
                    if (view.Items(SVGIO_ALLVIEW | SVGIO_FLAG_VIEWORDER, ref arrayId, out arrayObject) < 0 || arrayObject is null) continue;
                    var array = (IShellItemArray)arrayObject;
                    if (array.GetCount(out uint itemCount) < 0) continue;
                    var ordered = new List<string>();
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (uint j = 0; j < itemCount; j++)
                    {
                        IShellItem? item = null;
                        IntPtr name = IntPtr.Zero;
                        try
                        {
                            if (array.GetItemAt(j, out item) < 0 || item is null) continue;
                            const uint SIGDN_FILESYSPATH = 0x80058000;
                            if (item.GetDisplayName(SIGDN_FILESYSPATH, out name) < 0 || name == IntPtr.Zero) continue;
                            string? path = Marshal.PtrToStringUni(name);
                            if (string.IsNullOrEmpty(path) || !extensions.Contains(Path.GetExtension(path)) || !File.Exists(path)) continue;
                            path = Path.GetFullPath(path);
                            if (seen.Add(path)) ordered.Add(path);
                        }
                        finally
                        {
                            if (name != IntPtr.Zero) Marshal.FreeCoTaskMem(name);
                            Release(item);
                        }
                    }
                    if (!seen.Contains(selected)) continue;
                    if (score > bestScore) { best = ordered; bestScore = score; }
                    if (score == 6) break;
                }
                catch { }
                finally { Release(selectionObject); Release(arrayObject); Release(viewObject); Release(browserObject); Release(document); Release(window); }
            }
            return best;
        }
        finally { Release(windows); Release(shell); }
    }

    private static bool SamePath(string a, string b)
    {
        try { return string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }

    [SupportedOSPlatform("windows")]
    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
            try { Marshal.ReleaseComObject(value); } catch { }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int StrCmpLogicalW(string a, string b);

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface INativeServiceProvider
    {
        [PreserveSig] int QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object? result);
    }

    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellBrowser
    {
        void GetWindow(); void ContextSensitiveHelp(); void InsertMenusSB(); void SetMenuSB();
        void RemoveMenusSB(); void SetStatusTextSB(); void EnableModelessSB(); void TranslateAcceleratorSB();
        void BrowseObject(); void GetViewStateStream(); void GetControlWindow(); void SendControlMsg();
        [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object? view);
    }

    [ComImport, Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFolderView
    {
        void GetCurrentViewMode(); void SetCurrentViewMode(); void GetFolder(); void Item(); void ItemCount();
        [PreserveSig] int Items(uint flags, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object? items);
    }

    [ComImport, Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemArray
    {
        void BindToHandler(); void GetPropertyStore(); void GetPropertyDescriptionList(); void GetAttributes();
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetItemAt(uint index, out IShellItem? item);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(); void GetParent();
        [PreserveSig] int GetDisplayName(uint nameType, out IntPtr name);
    }
}
