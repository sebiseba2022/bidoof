using System;
using System.Threading;
using System.Windows.Forms;

namespace Bidoof;

internal static class Program
{
    private const string MutexName = "Local\\BidoofTrayAppMutex";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            // Already running in the system tray.
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
