using Certif.Desktop;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: Certif.Snapshot <data-directory> <png-output>");
    return 2;
}

int exitCode = 0;
var uiThread = new Thread(() =>
{
    try
    {
        App.DataRoot = Path.GetFullPath(args[0]);
        var connection = Environment.GetEnvironmentVariable("CERTIF_TEST_MYSQL");
        if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Indiquez une base dédiée dans CERTIF_TEST_MYSQL.");
        Certif.Core.DatabaseSettings.UseConnectionString(connection);
        string output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        var app = new App();
        app.InitializeComponent();
        var window = new MainWindow();
        app.MainWindow = window;
        window.Show();
        var frame = new DispatcherFrame();
        window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            window.UpdateLayout();
            var dpi = VisualTreeHelper.GetDpi(window);
            int width = (int)Math.Ceiling(window.ActualWidth * dpi.DpiScaleX);
            int height = (int)Math.Ceiling(window.ActualHeight * dpi.DpiScaleY);
            var bitmap = new RenderTargetBitmap(width, height, 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Pbgra32);
            bitmap.Render(window);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = File.Create(output)) encoder.Save(stream);
            window.Close();
            frame.Continue = false;
        }));
        Dispatcher.PushFrame(frame);
        if (!File.Exists(output)) exitCode = 1;
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine(exception);
        exitCode = 1;
    }
});
uiThread.SetApartmentState(ApartmentState.STA);
uiThread.Start();
uiThread.Join();
return exitCode;
