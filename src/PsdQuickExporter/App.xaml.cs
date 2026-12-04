using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Windows;

namespace PsdQuickExporter;

public partial class App : Application
{
    private const string MutexName = "PsdQuickExporter_SingleInstance_Mutex";
    private const string PipeName = "PsdQuickExporter_Pipe";

    private Mutex? _mutex;
    private CancellationTokenSource? _pipeCts;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(
                args.Exception.Message,
                "PsdQuickExporter Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        _mutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            ForwardArgsToRunningInstance(e.Args);
            Shutdown();
            return;
        }

        base.OnStartup(e);

        _mainWindow = new MainWindow(e.Args);
        MainWindow = _mainWindow;
        _mainWindow.Show();

        StartPipeListener();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _pipeCts?.Cancel();
        _pipeCts?.Dispose();
        if (_mutex is not null)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Mutex not owned by this thread.
            }

            _mutex.Dispose();
        }

        base.OnExit(e);
    }

    private static void ForwardArgsToRunningInstance(string[] args)
    {
        if (args.Length == 0)
            return;

        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(1500);
            var payload = Encoding.UTF8.GetBytes(string.Join('\n', args));
            client.Write(payload, 0, payload.Length);
            client.Flush();
        }
        catch (TimeoutException)
        {
        }
        catch (IOException)
        {
        }
    }

    private void StartPipeListener()
    {
        _pipeCts = new CancellationTokenSource();
        var token = _pipeCts.Token;

        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await using var server = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.In,
                        maxNumberOfServerInstances: 1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);

                    await server.WaitForConnectionAsync(token).ConfigureAwait(false);

                    using var reader = new StreamReader(server, Encoding.UTF8);
                    var payload = await reader.ReadToEndAsync(token).ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(payload))
                        continue;

                    var paths = payload.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    Dispatcher.Invoke(() =>
                    {
                        if (_mainWindow is null)
                            return;

                        _mainWindow.AddPaths(paths);
                        _mainWindow.Activate();
                        if (_mainWindow.WindowState == WindowState.Minimized)
                            _mainWindow.WindowState = WindowState.Normal;

                        _mainWindow.Topmost = true;
                        _mainWindow.Topmost = false;
                        _mainWindow.Focus();
                    });
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    break;
                }
                catch (IOException)
                {
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
            }
        }, token);
    }
}