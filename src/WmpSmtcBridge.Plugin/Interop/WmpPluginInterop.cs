using System;
using System.Runtime.InteropServices;

namespace WmpSmtcBridge.Interop
{
    // IWMPPluginUI from wmpplug.h: 4C5E8F9F-AD3E-4BF9-9753-FCD30D6D38DD.
    // Method order must match the native vtable exactly.
    [ComVisible(true)]
    [Guid("4C5E8F9F-AD3E-4BF9-9753-FCD30D6D38DD")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IWMPPluginUI
    {
        void SetCore(IntPtr pCore);

        void Create(IntPtr hwndParent, out IntPtr phwndWindow);

        void Destroy();

        void DisplayPropertyPage(IntPtr hwndParent);

        void GetProperty(
            [MarshalAs(UnmanagedType.LPWStr)] string pwszName,
            [MarshalAs(UnmanagedType.Struct)] out object pvarProperty);

        void SetProperty(
            [MarshalAs(UnmanagedType.LPWStr)] string pwszName,
            [MarshalAs(UnmanagedType.Struct)] object pvarProperty);

        void TranslateAccelerator(IntPtr lpmsg);
    }
}
