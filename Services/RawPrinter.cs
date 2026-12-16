using System.ComponentModel;
using System.Runtime.InteropServices;

namespace PrestamoEspecial.Services;

public static class RawPrinter
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DocInfo
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string DocName;
        [MarshalAs(UnmanagedType.LPWStr)] public string? OutputFile;
        [MarshalAs(UnmanagedType.LPWStr)] public string DataType;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool OpenPrinter(string printerName, out IntPtr handle, IntPtr defaults);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr handle);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int StartDocPrinter(IntPtr handle, int level, ref DocInfo docInfo);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr handle);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr handle);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr handle);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr handle, byte[] data, int count, out int written);

    private const int ErrorInvalidPrinterName = 1801;

    public static void Enviar(string impresora, string documento, byte[] datos)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("La impresión directa solo está disponible en Windows.");

        if (!OpenPrinter(impresora, out var handle, IntPtr.Zero))
        {
            var error = Marshal.GetLastWin32Error();
            throw new InvalidOperationException(error == ErrorInvalidPrinterName
                ? $"No se encontró la impresora '{impresora}'. Instálela en Windows o ajuste \"Recibo:Impresora\" en appsettings.json."
                : $"No se pudo abrir la impresora '{impresora}': {new Win32Exception(error).Message}");
        }

        try
        {
            var info = new DocInfo { DocName = documento, OutputFile = null, DataType = "RAW" };
            if (StartDocPrinter(handle, 1, ref info) == 0) throw Fallo("iniciar el documento");
            try
            {
                if (!StartPagePrinter(handle)) throw Fallo("iniciar la página");
                try
                {
                    if (!WritePrinter(handle, datos, datos.Length, out var escritos) || escritos != datos.Length)
                        throw Fallo("enviar los datos");
                }
                finally { EndPagePrinter(handle); }
            }
            finally { EndDocPrinter(handle); }
        }
        finally { ClosePrinter(handle); }
    }

    private static InvalidOperationException Fallo(string paso) =>
        new($"Error de impresión al {paso}: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");
}
