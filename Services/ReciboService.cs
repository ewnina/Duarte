using System.Text;
using Microsoft.Extensions.Options;
using PrestamoEspecial.Models;

namespace PrestamoEspecial.Services;

public class ReciboOptions
{
    public string Impresora { get; set; } = "EPSON TM-U220";
    public int Columnas { get; set; } = 40;
    public string Empresa { get; set; } = "PrestamoEspecial";
    public string Direccion { get; set; } = "";
    public string Telefono { get; set; } = "";
    public bool CortarPapel { get; set; } = true;
    public int LineasFinales { get; set; } = 4;
}

public record ReciboGenerado(string Vista, byte[] Datos);

public record ReciboVista(Pago Pago, string Texto);

public class ReciboService(ConfiguracionService configuracion)
{
    private static readonly Encoding Pc850 = CrearPc850();

    private static Encoding CrearPc850()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(850);
    }

    public async Task<ReciboGenerado> GenerarAsync(Pago pago, string cliente) =>
        Generar(pago, cliente, await configuracion.ObtenerAsync());

    public ReciboGenerado Generar(Pago pago, string cliente, Configuracion cfg)
    {
        var cols = Math.Clamp(cfg.Columnas, 20, 80);
        var b = new EscPosBuilder(cols, Pc850);

        b.Centro(cfg.Empresa.ToUpperInvariant(), grande: true, negrita: true);
        if (!string.IsNullOrWhiteSpace(cfg.Rnc)) b.Centro("RNC: " + cfg.Rnc);
        if (!string.IsNullOrWhiteSpace(cfg.Direccion)) b.Centro(cfg.Direccion);
        if (!string.IsNullOrWhiteSpace(cfg.Telefono)) b.Centro("Tel: " + cfg.Telefono);
        b.Separador();
        b.Linea("RECIBO DE PAGO", $"No. {pago.Id:D6}", negrita: true);
        b.Linea("Fecha de recibo:", DateTime.Now.ToString("dd/MM/yyyy hh:mm tt", System.Globalization.CultureInfo.InvariantCulture));
        b.Linea("Fecha de pago:", pago.Fecha.ToString("dd/MM/yyyy"));
        b.Linea("Préstamo:", $"#{pago.PrestamoId}");
        b.Texto("Cliente: " + cliente);
        b.Separador();
        b.Linea("MONTO PAGADO:", Dinero(pago.Monto), negrita: true);
        b.Linea("  Aplicado a interés:", Dinero(pago.MontoInteres));
        b.Linea("  Aplicado a capital:", Dinero(pago.MontoCapital));
        b.Separador();
        b.Linea("Saldo capital:", Dinero(pago.SaldoCapitalDespues));
        b.Linea("Interés pendiente:", Dinero(pago.InteresPendienteDespues));
        if (!string.IsNullOrWhiteSpace(pago.Nota)) b.Texto("Nota: " + pago.Nota);
        b.Separador();
        b.Centro("Gracias por su pago");
        b.Final(cfg.LineasFinales, cfg.CortarPapel);

        return new ReciboGenerado(b.Vista, b.Datos);
    }

    public async Task ImprimirAsync(Pago pago, string cliente)
    {
        var cfg = await configuracion.ObtenerAsync();
        RawPrinter.Enviar(cfg.Impresora, $"Recibo {pago.Id:D6}", Generar(pago, cliente, cfg).Datos);
    }

    public async Task ImprimirPruebaAsync()
    {
        var cfg = await configuracion.ObtenerAsync();
        var pago = new Pago
        {
            Id = 0,
            PrestamoId = 0,
            Fecha = DateOnly.FromDateTime(DateTime.Today),
            Monto = 1234.56m,
            MontoInteres = 234.56m,
            MontoCapital = 1000m,
            SaldoCapitalDespues = 4000m,
            InteresPendienteDespues = 0m,
            Nota = "PRUEBA ñ á é í ó ú Ñ"
        };
        RawPrinter.Enviar(cfg.Impresora, "Prueba de impresora", Generar(pago, "CLIENTE DE PRUEBA", cfg).Datos);
    }

    public async Task<string> NombreImpresoraAsync() => (await configuracion.ObtenerAsync()).Impresora;

    private static string Dinero(decimal v) => v.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);

    private sealed class EscPosBuilder
    {
        private readonly int _cols;
        private readonly Encoding _enc;
        private readonly List<byte> _bytes = [];
        private readonly StringBuilder _vista = new();

        public EscPosBuilder(int cols, Encoding enc)
        {
            _cols = cols;
            _enc = enc;
            _bytes.AddRange([0x1B, 0x40]);       // ESC @  inicializar
            _bytes.AddRange([0x1B, 0x74, 0x02]); // ESC t 2  página de códigos PC850
        }

        public string Vista => _vista.ToString();
        public byte[] Datos => [.. _bytes];

        public void Centro(string texto, bool grande = false, bool negrita = false)
        {
            var ancho = grande && texto.Length * 2 <= _cols ? 2 : 1;
            texto = Recortar(texto, _cols / ancho);
            var relleno = new string(' ', Math.Max(0, (_cols - texto.Length * ancho) / 2 / ancho));
            Escribir(relleno + texto, ancho == 2, negrita);
        }

        public void Linea(string izq, string der, bool negrita = false)
        {
            izq = Recortar(izq, Math.Max(0, _cols - der.Length - 1));
            Escribir(izq + new string(' ', Math.Max(1, _cols - izq.Length - der.Length)) + der, false, negrita);
        }

        public void Texto(string texto, bool negrita = false)
        {
            while (texto.Length > _cols)
            {
                Escribir(texto[.._cols], false, negrita);
                texto = texto[_cols..];
            }
            Escribir(texto, false, negrita);
        }

        public void Separador() => Escribir(new string('-', _cols), false, false);

        public void Final(int lineas, bool cortar)
        {
            _bytes.AddRange([0x1B, 0x64, (byte)Math.Clamp(lineas, 0, 255)]); // ESC d n  avanzar n líneas
            if (cortar) _bytes.AddRange([0x1B, 0x69]);                       // ESC i  corte
            _vista.AppendLine().AppendLine();
        }

        private void Escribir(string linea, bool doble, bool negrita)
        {
            if (negrita) _bytes.AddRange([0x1B, 0x45, 0x01]);          // ESC E 1  énfasis
            if (doble) _bytes.AddRange([0x1B, 0x21, 0x20]);            // ESC ! 0x20  doble ancho
            _bytes.AddRange(_enc.GetBytes(linea));
            _bytes.Add(0x0A);
            if (doble) _bytes.AddRange([0x1B, 0x21, 0x00]);
            if (negrita) _bytes.AddRange([0x1B, 0x45, 0x00]);
            _vista.AppendLine(doble ? string.Concat(linea.Select(c => c + " ")).TrimEnd() : linea);
        }

        private static string Recortar(string s, int max) => s.Length <= max ? s : s[..max];
    }
}
