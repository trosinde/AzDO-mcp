using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AzdoMcp.Manager;
using AzdoMcp.Manager.Core.ViewModels;
using AzdoMcp.Manager.Tray;

namespace AzdoMcp.Screenshots;

/// <summary>
/// Renders the real Manager views with placeholder data (see <see cref="Fixture"/>) to PNG files:
/// docs/manual/images/*.png for the manual and docs/assets/*.png for the README.
/// Usage: Screenshots.exe [repository root]. Exit code 1 when a view fails to render.
/// </summary>
public static class Program
{
    /// <summary>Pixels per DIP: 2 gives sharp images on high-density screens; the docs show them at half size.</summary>
    private const double Scale = 2.0;

    [STAThread]
    public static int Main(string[] args)
    {
        var root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
        var manual = Path.Combine(root, "docs", "manual", "images");
        var assets = Path.Combine(root, "docs", "assets");
        if (!Directory.Exists(manual) || !Directory.Exists(assets))
        {
            Console.Error.WriteLine($"docs/manual/images or docs/assets not found below {root}.");
            return 2;
        }

        // A pipe of its own, so a running Manager on the same machine is never touched.
        Environment.SetEnvironmentVariable("AZDOMCP_PIPE", "AzdoMcp-Screenshots-" + Guid.NewGuid().ToString("N"));

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown, ThemeMode = ThemeMode.Light };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/AzdoMcp.Manager;component/Themes/Theme.xaml", UriKind.Absolute),
        });

        var exit = 0;
        app.Startup += async (_, _) =>
        {
            try
            {
                await RunAsync(manual, assets);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                exit = 1;
            }
            finally
            {
                app.Shutdown(exit);
            }
        };
        app.Run();
        return exit;
    }

    private static async Task RunAsync(string manual, string assets)
    {
        await using var fx = await Fixture.CreateAsync(Dispatcher.CurrentDispatcher);
        var vm = new MainViewModel(fx.Context);
        // The views come from the real MainWindow, but are shown in a borderless host of a fixed size: the runner's screen is
        // small, and Windows shrinks a normal window to the screen.
        var window = new MainWindow { DataContext = vm, AllowClose = true };
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        var host = new Border
        {
            Child = content,
            Width = 1344,
            Height = 820,
            DataContext = vm,
            Background = window.Background,
            UseLayoutRounding = true,
        };
        TextOptions.SetTextFormattingMode(host, TextFormattingMode.Display);
        TextElement.SetFontFamily(host, window.FontFamily);
        TextElement.SetForeground(host, window.Foreground);
        foreach (var key in window.Resources.Keys)
        {
            host.Resources[key] = window.Resources[key];
        }

        using var source = new HwndSource(new HwndSourceParameters("AzdoMcp screenshots", 1344, 820)
        {
            PositionX = -20000,
            PositionY = -20000,
            WindowStyle = unchecked((int)0x90000000), // WS_POPUP | WS_VISIBLE
            ExtendedWindowStyle = 0x00000080, // WS_EX_TOOLWINDOW: not in the taskbar
        })
        {
            RootVisual = host,
        };

        async Task Page(string key, string? arg, Func<Task>? prepare, params string[] files)
        {
            vm.Navigate(key, arg);
            if (prepare is not null)
            {
                await prepare();
            }

            await SettleAsync();
            HidePaths(host, fx.Profile);
            var png = Render(host, null);
            foreach (var file in files)
            {
                Save(png, file);
            }
        }

        await Page("overview", null, null, Path.Combine(manual, "overview.png"), Path.Combine(assets, "hero.png"));
        await Page("connections", fx.ServerConnectionId, null, Path.Combine(manual, "connections.png"));
        await Page("wizard", fx.ServerConnectionId, async () =>
        {
            await WaitAsync(() => vm.Wizard.Rows.Count > 0, "discovery rows");
        }, Path.Combine(manual, "discovery.png"), Path.Combine(assets, "feature-discovery.png"));
        await Page("rescan", fx.ServerConnectionId, async () =>
        {
            await WaitAsync(() => vm.Rescan.ChangedRows.Count > 0 || vm.Rescan.NewRows.Count > 0, "rescan rows");
        }, Path.Combine(manual, "rescan.png"));
        await Page("tools", null, () =>
        {
            // Work items write opened down to the connection, so the levels and an override are visible.
            foreach (var root in vm.Permissions.Roots.Where(r => r.Group == AzdoMcp.Core.ToolGroup.WorkItemsWrite))
            {
                root.IsExpanded = true;
                foreach (var child in root.Children.Take(1))
                {
                    child.IsExpanded = true;
                }
            }

            return Task.CompletedTask;
        }, Path.Combine(manual, "permissions.png"));
        await Page("clients", null, null, Path.Combine(manual, "clients.png"), Path.Combine(assets, "feature-clients.png"));
        await Page("log", null, () =>
        {
            var approvals = fx.Context.Host.PendingApprovals;
            var pending = approvals.Count > 0 ? approvals[0] : null;
            if (pending is not null)
            {
                vm.ShowApproval(pending.RequestId);
            }

            return Task.CompletedTask;
        }, Path.Combine(manual, "log.png"), Path.Combine(assets, "feature-log.png"));

        // Tools & permissions with the approval window in front: the README picture for "you decide".
        vm.Navigate("tools", null);
        await SettleAsync();
        var request = fx.Context.Host.PendingApprovals[0];
        var approval = new ApprovalWindow(request) { ShowActivated = false, ShowInTaskbar = false, Left = -20000, Top = -20000 };
        approval.Show();
        await SettleAsync();
        var page = (FrameworkElement)host;
        var toast = (FrameworkElement)approval.Content;
        Save(Render(page, (toast, new Point(page.ActualWidth - toast.ActualWidth - 24, page.ActualHeight - toast.ActualHeight - 24))),
            Path.Combine(assets, "feature-permissions.png"));

        // Tray menu and approval window side by side.
        vm.RefreshTray();
        var menu = new TrayMenuWindow { DataContext = vm, ShowActivated = false, ShowInTaskbar = false, Left = -20000, Top = -20000 };
        menu.Show();
        await SettleAsync();
        Save(SideBySide((FrameworkElement)menu.Content, toast), Path.Combine(manual, "tray.png"));

        approval.Close();
        menu.Close();
        window.Close();
    }

    /// <summary>
    /// Replaces the temporary profile folder (e.g. C:\Users\runneradmin\AppData\Local\Temp\...) in every text with
    /// the placeholder <see cref="Fixture.DisplayProfile"/>, plain and JSON-escaped.
    /// </summary>
    private static void HidePaths(DependencyObject root, string profile)
    {
        var pairs = new[]
        {
            (profile, Fixture.DisplayProfile),
            (profile.Replace(@"\", @"\\"), Fixture.DisplayProfile.Replace(@"\", @"\\")),
        };

        string Fix(string text) => pairs.Aggregate(text, (t, p) => t.Replace(p.Item1, p.Item2, StringComparison.OrdinalIgnoreCase));

        void Walk(DependencyObject node)
        {
            if (node is TextBox box && Fix(box.Text) is var boxText && boxText != box.Text)
            {
                box.Text = boxText;
            }
            else if (node is TextBlock block && Fix(block.Text) is var blockText && blockText != block.Text)
            {
                block.Text = blockText;
            }

            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                Walk(VisualTreeHelper.GetChild(node, i));
            }
        }

        Walk(root);
        if (root is UIElement element)
        {
            element.UpdateLayout();
        }
    }

    /// <summary>Lets bindings, async commands and layout finish.</summary>
    private static async Task SettleAsync()
    {
        for (var i = 0; i < 8; i++)
        {
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            await Task.Delay(60);
        }
    }

    private static async Task WaitAsync(Func<bool> condition, string what)
    {
        for (var i = 0; i < 100; i++)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Screenshot fixture: {what} did not appear.");
    }

    private static RenderTargetBitmap Render(FrameworkElement element, (FrameworkElement Visual, Point At)? overlay)
    {
        element.UpdateLayout();
        var size = new Size(element.ActualWidth, element.ActualHeight);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Background(element), null, new Rect(size));
            dc.DrawRectangle(new VisualBrush(element), null, new Rect(size));
            if (overlay is { } o)
            {
                var r = new Rect(o.At, new Size(o.Visual.ActualWidth, o.Visual.ActualHeight));
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(40, 0, 0, 0)), null, new Rect(r.X + 2, r.Y + 4, r.Width, r.Height));
                dc.DrawRectangle(Background(o.Visual), null, r);
                dc.DrawRectangle(new VisualBrush(o.Visual), null, r);
            }
        }

        return Bitmap(visual, size);
    }

    private static RenderTargetBitmap SideBySide(FrameworkElement left, FrameworkElement right)
    {
        left.UpdateLayout();
        right.UpdateLayout();
        const double gap = 32;
        const double pad = 24;
        var size = new Size(pad + left.ActualWidth + gap + right.ActualWidth + pad,
            pad + Math.Max(left.ActualHeight, right.ActualHeight) + pad);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle((Brush)Application.Current.Resources["WindowBg"], null, new Rect(size));
            var l = new Rect(pad, pad, left.ActualWidth, left.ActualHeight);
            var r = new Rect(pad + left.ActualWidth + gap, pad, right.ActualWidth, right.ActualHeight);
            foreach (var (v, rect) in new[] { (left, l), (right, r) })
            {
                dc.DrawRectangle(Background(v), new Pen(new SolidColorBrush(Color.FromArgb(50, 0, 0, 0)), 1), rect);
                dc.DrawRectangle(new VisualBrush(v), null, rect);
            }
        }

        return Bitmap(visual, size);
    }

    private static Brush Background(FrameworkElement element) =>
        (element as Control)?.Background ?? (element as Panel)?.Background ?? (element as Border)?.Background
        ?? (Window.GetWindow(element)?.Background) ?? Brushes.White;

    private static RenderTargetBitmap Bitmap(Visual visual, Size size)
    {
        var bmp = new RenderTargetBitmap((int)Math.Ceiling(size.Width * Scale), (int)Math.Ceiling(size.Height * Scale), 96 * Scale, 96 * Scale, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }

    private static void Save(RenderTargetBitmap png, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(png));
        using var file = File.Create(path);
        encoder.Save(file);
        Console.WriteLine($"{path} ({png.PixelWidth}x{png.PixelHeight})");
    }
}
