using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using WmpSmtcBridge.Interop;

namespace WmpSmtcBridge
{
    [ComVisible(true)]
    [Guid("AEC06E8E-6DDC-4751-A2A1-8294F74141A7")]
    [ClassInterface(ClassInterfaceType.None)]
    [ProgId("WmpSmtcBridge.Plugin")]
    public sealed class WmpSmtcPlugin : IWMPPluginUI
    {
        private WmpBridge _bridge;

        static WmpSmtcPlugin()
        {
            AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
                BridgeLog.Error("Unhandled exception in wmplayer.exe: " + args.ExceptionObject);
        }

        public void SetCore(IntPtr pCore)
        {
            try
            {
                BridgeLog.Info("SetCore called. core=" + pCore.ToString("X") + " assembly=" + typeof(WmpSmtcPlugin).Assembly.Location);

                var previous = _bridge;
                _bridge = null;
                if (previous != null)
                {
                    previous.Dispose();
                }

                if (pCore == IntPtr.Zero)
                {
                    BridgeLog.Info("SetCore received a null core; bridge idle.");
                    return;
                }

                var bridge = new WmpBridge(pCore);
                _bridge = bridge;
                bridge.Start();
            }
            catch (Exception exception)
            {
                BridgeLog.Error("SetCore failed.", exception);
            }
        }

        public void Create(IntPtr hwndParent, out IntPtr phwndWindow)
        {
            phwndWindow = IntPtr.Zero;
        }

        public void Destroy()
        {
            try
            {
                BridgeLog.Info("Destroy called.");
                var bridge = _bridge;
                _bridge = null;
                if (bridge != null)
                {
                    bridge.Dispose();
                }
            }
            catch (Exception exception)
            {
                BridgeLog.Error("Destroy failed.", exception);
            }
        }

        public void DisplayPropertyPage(IntPtr hwndParent)
        {
        }

        public void GetProperty(string pwszName, out object pvarProperty)
        {
            pvarProperty = null;
        }

        public void SetProperty(string pwszName, object pvarProperty)
        {
        }

        public void TranslateAccelerator(IntPtr lpmsg)
        {
        }

        private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
        {
            try
            {
                var directory = Path.GetDirectoryName(typeof(WmpSmtcPlugin).Assembly.Location);
                var path = Path.Combine(directory, new AssemblyName(args.Name).Name + ".dll");
                return File.Exists(path) ? Assembly.LoadFrom(path) : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
