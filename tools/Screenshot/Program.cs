using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater.Tools.Screenshot
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            string pricesOutput = Path.GetFullPath(args.Length > 0 ? args[0] : "images/plutoPriceUpdater.png");
            string collectionOutput = Path.GetFullPath(args.Length > 1 ? args[1] : "images/plutoPriceUpdaterCollection.png");
            string template = Path.GetFullPath(args.Length > 2 ? args[2] : "Template.ods");
            string addCardOutput = Path.GetFullPath(args.Length > 3 ? args[3] : "images/plutoPriceUpdaterAddCard.png");

            AppBuilder.Configure<App>()
                .UseSkia()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .WithInterFont()
                .SetupWithoutStarting();

            var window = new MainWindow();
            window.Show();

            var tabs = window.FindControl<TabControl>("Tabs")
                ?? throw new InvalidOperationException("Tabs control not found.");
            var collection = window.FindControl<CollectionView>("Collection")
                ?? throw new InvalidOperationException("Collection view not found.");

            SelectTab(tabs, "Update Prices");
            Pump();
            Capture(window, pricesOutput);

            SelectTab(tabs, "Collection");
            Task load = collection.LoadAsync(template);
            while (!load.IsCompleted)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(50);
            }
            load.GetAwaiter().GetResult();

            Pump();
            Capture(window, collectionOutput);

            string copyDir = Path.Combine(Path.GetTempPath(), "PlutoPriceUpdaterScreenshot-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(copyDir);
            string copy = Path.Combine(copyDir, "My Collection.ods");
            File.Copy(template, copy);
            try
            {
                Wait(collection.LoadAsync(copy));
                Wait(collection.ShowAddCardSearchAsync(PlutoPrice_Updater.Core.GameType.YuGiOh, "red-eyes black dragon lob", "LOB-070"));
                Pump();
                Capture(window, addCardOutput);
            }
            finally
            {
                try { Directory.Delete(copyDir, true); } catch { }
            }

            Environment.Exit(0);
            return 0;
        }

        private static void SelectTab(TabControl tabs, string header)
        {
            tabs.SelectedItem = tabs.Items.OfType<TabItem>().FirstOrDefault(t => (t.Header as string) == header)
                ?? throw new InvalidOperationException($"Tab \"{header}\" not found.");
        }

        private static void Wait(Task task)
        {
            while (!task.IsCompleted)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(50);
            }
            task.GetAwaiter().GetResult();
        }

        private static void Pump()
        {
            for (int i = 0; i < 30; i++)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(100);
            }
        }

        private static void Capture(Window window, string output)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            var frame = window.CaptureRenderedFrame()
                ?? throw new InvalidOperationException("No frame was rendered.");
            frame.Save(output, PngBitmapEncoderOptions.Default);
            Console.WriteLine($"Saved {output}");
        }
    }
}
