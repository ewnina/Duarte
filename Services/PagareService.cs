using System.Globalization;
using System.Text.RegularExpressions;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;
using PrestamoEspecial.Models;

namespace PrestamoEspecial.Services;

public partial class PagareService
{
    private static readonly string[] MesesEs =
        ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];

    private const string Linea = "________________________";

    public const string TituloPorDefecto = "PAGARÉ";

    public static readonly (string Nombre, string Descripcion)[] Variables =
    [
        ("DEUDOR", "Nombre del cliente, en mayúsculas"),
        ("DEUDOR_CEDULA", "Cédula del cliente (o una línea en blanco si no la tiene)"),
        ("DEUDOR_DIRECCION", "Dirección del cliente"),
        ("DEUDOR_TELEFONO", "Teléfono 1 del cliente"),
        ("ACREEDOR", "Nombre de la empresa, en mayúsculas"),
        ("ACREEDOR_RNC", "\", titular del RNC No. …\" si la empresa tiene RNC; si no, queda vacío"),
        ("ACREEDOR_DOMICILIO", "\", con domicilio en …\" si la empresa tiene dirección; si no, queda vacío"),
        ("REPRESENTANTE", "Representante de la empresa"),
        ("NUMERO", "Número del pagaré (ejemplo: 000015)"),
        ("MONTO", "Monto con símbolo (ejemplo: RD$ 21,500.50)"),
        ("MONTO_LETRAS", "Monto en letras"),
        ("INTERES", "Interés mensual en letras y número (ejemplo: diez por ciento (10%))"),
        ("CUOTA", "Interés mensual en dinero con símbolo"),
        ("CUOTA_LETRAS", "Interés mensual en letras"),
        ("DIA_PAGO", "Día del mes en que vence el interés"),
        ("FECHA", "Fecha del préstamo (ejemplo: 1 de diciembre de 2026)"),
        ("CIUDAD", "Ciudad configurada"),
        ("LUGAR_Y_FECHA", "Frase completa: en la ciudad de …, a los … días del mes de … del año …"),
        ("MONEDA", "Símbolo de la moneda")
    ];

    public const string PlantillaPorDefecto = """
        Yo, **{{DEUDOR}}**, mayor de edad, portador(a) de la Cédula de Identidad y Electoral No. {{DEUDOR_CEDULA}}, domiciliado(a) y residente en {{DEUDOR_DIRECCION}}, teléfono {{DEUDOR_TELEFONO}}, en lo adelante **EL DEUDOR**; por medio del presente **PAGARÉ** me comprometo y obligo a pagar, incondicionalmente, a la orden de **{{ACREEDOR}}**{{ACREEDOR_RNC}}{{ACREEDOR_DOMICILIO}}, en lo adelante **EL ACREEDOR**, o a quien sus derechos represente, en su domicilio o en el lugar que éste indique, la suma de **{{MONTO_LETRAS}} ({{MONTO}})**, valor que he recibido a mi entera satisfacción en fecha {{FECHA}}.

        **PRIMERO: INTERESES.** EL DEUDOR pagará a EL ACREEDOR, sobre el capital adeudado, un interés de **{{INTERES}} mensual**, equivalente a **{{CUOTA_LETRAS}} ({{CUOTA}})** por mes, pagadero por mensualidades vencidas, el día **{{DIA_PAGO}}** de cada mes (o el último día del mes cuando éste no tuviere ese día). Mientras EL DEUDOR haya abonado menos del cincuenta por ciento (50%) del capital original, el interés mensual se mantendrá en la suma indicada, aun cuando realice abonos parciales. Una vez que los abonos a capital alcancen el cincuenta por ciento (50%) del monto original, el interés mensual se reducirá al cincuenta por ciento (50%) de dicha suma y se mantendrá así hasta la total cancelación de la deuda.

        **SEGUNDO: PLAZO Y ABONOS.** Este pagaré no tiene fecha de vencimiento determinada; el capital será exigible a la vista, en cualquier momento, a simple requerimiento de EL ACREEDOR, o cuando EL DEUDOR decida cancelarlo. EL DEUDOR podrá realizar abonos al capital en cualquier momento. Todo pago se aplicará primero a los intereses vencidos y el excedente, si lo hubiere, al capital. EL ACREEDOR entregará a EL DEUDOR un recibo por cada pago realizado.

        **TERCERO: INCUMPLIMIENTO.** La falta de pago de los intereses en la fecha indicada facultará a EL ACREEDOR, sin necesidad de intimación ni puesta en mora previa, a exigir el pago inmediato del capital y de los intereses adeudados, y a iniciar las acciones legales que correspondan para su cobro.

        **CUARTO: GASTOS DE COBRANZA.** Serán a cargo de EL DEUDOR todos los gastos, costas y honorarios profesionales, judiciales y extrajudiciales, que EL ACREEDOR incurra para obtener el cobro de este pagaré.

        **QUINTO: ELECCIÓN DE DOMICILIO Y JURISDICCIÓN.** Para todos los fines y consecuencias legales de este pagaré, EL DEUDOR hace elección de domicilio en la dirección arriba indicada y se somete a la jurisdicción de los tribunales competentes de {{CIUDAD}}.

        EL DEUDOR declara que ha leído y comprendido el contenido íntegro de este pagaré, que lo suscribe de manera libre y voluntaria, y que lo acepta en todas sus partes.

        Hecho y firmado {{LUGAR_Y_FECHA}}.
        """;

    [GeneratedRegex(@"\{\{\s*(\w+)\s*\}\}")]
    private static partial Regex VariableRegex();

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex SeparadorParrafos();

    static PagareService()
    {
        GlobalFontSettings.FontResolver = new FuentesWindows();
    }

    private sealed class FuentesWindows : IFontResolver
    {
        private static readonly string Carpeta = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
            new(isBold && isItalic ? "timesbi" : isBold ? "timesbd" : isItalic ? "timesi" : "times");

        public byte[]? GetFont(string faceName) => File.ReadAllBytes(Path.Combine(Carpeta, faceName + ".ttf"));
    }

    public static IReadOnlyList<string> VariablesDesconocidas(string? texto) =>
        VariableRegex().Matches(texto ?? "")
            .Select(m => m.Groups[1].Value.ToUpperInvariant())
            .Where(n => !Variables.Any(v => v.Nombre == n))
            .Distinct()
            .ToList();

    public byte[] Generar(Prestamo p, Configuracion cfg)
    {
        var cliente = p.Cliente!;
        var numero = $"{p.Id:D6}";
        var titulo = string.IsNullOrWhiteSpace(cfg.PagareTitulo) ? TituloPorDefecto : cfg.PagareTitulo.Trim();
        var variables = CrearVariables(p, cfg);

        var doc = new Document();
        doc.Info.Title = $"{titulo} No. {numero}";
        doc.Info.Author = cfg.Empresa;

        var normal = doc.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Times New Roman";
        normal.Font.Size = 11.5;
        normal.ParagraphFormat.Alignment = ParagraphAlignment.Justify;
        normal.ParagraphFormat.SpaceAfter = "7pt";
        normal.ParagraphFormat.LineSpacingRule = LineSpacingRule.Multiple;
        normal.ParagraphFormat.LineSpacing = 1.12;

        var sec = doc.AddSection();
        sec.PageSetup.PageFormat = PageFormat.Letter;
        sec.PageSetup.LeftMargin = "2.5cm";
        sec.PageSetup.RightMargin = "2.5cm";
        sec.PageSetup.TopMargin = "2.2cm";
        sec.PageSetup.BottomMargin = "2.2cm";

        var pie = sec.Footers.Primary.AddParagraph();
        pie.Format.Alignment = ParagraphAlignment.Center;
        pie.Format.Font.Size = 9;
        pie.AddText($"{titulo} No. {numero}  —  Página ");
        pie.AddPageField();
        pie.AddText(" de ");
        pie.AddNumPagesField();

        var encabezado = sec.AddParagraph(titulo.ToUpperInvariant());
        encabezado.Format.Alignment = ParagraphAlignment.Center;
        encabezado.Format.Font.Size = 22;
        encabezado.Format.Font.Bold = true;
        encabezado.Format.SpaceAfter = "2pt";

        var sub = sec.AddParagraph($"No. {numero}");
        sub.Format.Alignment = ParagraphAlignment.Center;
        sub.Format.Font.Size = 12;
        sub.Format.SpaceAfter = "10pt";

        var bueno = sec.AddParagraph();
        bueno.Format.Alignment = ParagraphAlignment.Center;
        bueno.Format.Borders.Width = 0.75;
        bueno.Format.Borders.Distance = "5pt";
        bueno.Format.SpaceAfter = "14pt";
        bueno.AddFormattedText($"BUENO POR {variables["MONTO"]}", TextFormat.Bold);

        var plantilla = string.IsNullOrWhiteSpace(cfg.PagareTexto) ? PlantillaPorDefecto : cfg.PagareTexto;
        var parrafos = SeparadorParrafos()
            .Split(plantilla.Replace("\r\n", "\n").Trim())
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToList();

        for (var i = 0; i < parrafos.Count; i++)
        {
            var par = Parrafo(sec, Sustituir(parrafos[i], variables));
            if (i == parrafos.Count - 1)
            {
                par.Format.KeepWithNext = true;
                par.Format.SpaceBefore = "6pt";
                par.Format.SpaceAfter = "14pt";
            }
        }

        var cedulaDeudor = string.IsNullOrWhiteSpace(cliente.Cedula) ? Linea : cliente.Cedula;
        Firmas(sec,
            ("EL DEUDOR", cliente.Nombre, "Cédula No. " + cedulaDeudor),
            ("EL ACREEDOR", string.IsNullOrWhiteSpace(cfg.Representante) ? cfg.Empresa : $"{cfg.Representante} — {cfg.Empresa}",
                "Cédula No. " + (string.IsNullOrWhiteSpace(cfg.RepresentanteCedula) ? Linea : cfg.RepresentanteCedula)));

        if (cfg.PagareTestigos)
        {
            Firmas(sec,
                ("TESTIGO", "Nombre: " + Linea[..16], "Cédula No. " + Linea),
                ("TESTIGO", "Nombre: " + Linea[..16], "Cédula No. " + Linea));
        }

        if (cfg.PagareNotario)
        {
            var notario = sec.AddParagraph();
            notario.Format.SpaceBefore = "10pt";
            notario.Format.KeepTogether = true;
            notario.Format.Borders.Width = 0.5;
            notario.Format.Borders.Distance = "6pt";
            notario.Format.Font.Size = 10.5;
            notario.AddFormattedText("LEGALIZACIÓN DE FIRMAS. ", TextFormat.Bold);
            notario.AddText("Yo, ______________________________________, Notario Público de los del número de ______________________, " +
                            "matrícula No. ____________, CERTIFICO Y DOY FE de que las firmas que anteceden fueron puestas libre y voluntariamente " +
                            "en mi presencia por las personas cuyos nombres figuran en este documento, quienes me han declarado que son las mismas " +
                            "que acostumbran a usar en todos los actos de su vida pública y privada. En la ciudad de ______________________, " +
                            "a los ______ días del mes de ______________________ del año ____________.");
            var firmaNotario = sec.AddParagraph("______________________________\nNotario Público");
            firmaNotario.Format.Alignment = ParagraphAlignment.Center;
            firmaNotario.Format.SpaceBefore = "30pt";
            firmaNotario.Format.KeepTogether = true;
        }

        var render = new PdfDocumentRenderer { Document = doc };
        render.RenderDocument();
        using var ms = new MemoryStream();
        render.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private static Dictionary<string, string> CrearVariables(Prestamo p, Configuracion cfg)
    {
        var cliente = p.Cliente!;
        var moneda = cfg.MonedaSimbolo;
        var ciudad = string.IsNullOrWhiteSpace(cfg.Ciudad) ? "______________________" : cfg.Ciudad.Trim();

        var dias = p.Fecha.Day == 1
            ? "al primer (1) día"
            : $"a los {DiaEnLetras(p.Fecha.Day)} ({p.Fecha.Day}) días";
        var lugarYFecha = $"en la ciudad de {ciudad}, {dias} del mes de {MesesEs[p.Fecha.Month - 1]} " +
                          $"del año {NumeroALetras.Entero(p.Fecha.Year).ToLowerInvariant()} ({p.Fecha.Year})";

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["DEUDOR"] = cliente.Nombre.ToUpperInvariant(),
            ["DEUDOR_CEDULA"] = string.IsNullOrWhiteSpace(cliente.Cedula) ? Linea : cliente.Cedula.Replace('-', '‑'),
            ["DEUDOR_DIRECCION"] = string.IsNullOrWhiteSpace(cliente.Direccion) ? Linea + Linea : cliente.Direccion,
            ["DEUDOR_TELEFONO"] = string.IsNullOrWhiteSpace(cliente.Telefono1) ? "______________" : cliente.Telefono1,
            ["ACREEDOR"] = cfg.Empresa.ToUpperInvariant(),
            ["ACREEDOR_RNC"] = string.IsNullOrWhiteSpace(cfg.Rnc) ? "" : $", titular del RNC No. {cfg.Rnc}",
            ["ACREEDOR_DOMICILIO"] = string.IsNullOrWhiteSpace(cfg.Direccion) ? "" : $", con domicilio en {cfg.Direccion}",
            ["REPRESENTANTE"] = string.IsNullOrWhiteSpace(cfg.Representante) ? Linea : cfg.Representante,
            ["NUMERO"] = $"{p.Id:D6}",
            ["MONTO"] = $"{moneda} {Dinero(p.Monto)}",
            ["MONTO_LETRAS"] = NumeroALetras.Moneda(p.Monto, cfg.MonedaNombre),
            ["INTERES"] = PorcentajeEnLetras(p.Interes),
            ["CUOTA"] = $"{moneda} {Dinero(p.Cuota)}",
            ["CUOTA_LETRAS"] = NumeroALetras.Moneda(p.Cuota, cfg.MonedaNombre),
            ["DIA_PAGO"] = p.Fecha.Day.ToString(CultureInfo.InvariantCulture),
            ["FECHA"] = FechaLarga(p.Fecha),
            ["CIUDAD"] = ciudad,
            ["LUGAR_Y_FECHA"] = lugarYFecha,
            ["MONEDA"] = moneda
        };
    }

    private static string Sustituir(string texto, Dictionary<string, string> variables) =>
        VariableRegex().Replace(texto, m => variables.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);

    private static Paragraph Parrafo(Section sec, string texto)
    {
        var par = sec.AddParagraph();
        var lineas = texto.Split('\n');
        for (var l = 0; l < lineas.Length; l++)
        {
            if (l > 0) par.AddLineBreak();
            var partes = lineas[l].Split("**");
            for (var i = 0; i < partes.Length; i++)
            {
                if (partes[i].Length == 0) continue;
                if (i % 2 == 1) par.AddFormattedText(partes[i], TextFormat.Bold);
                else par.AddText(partes[i]);
            }
        }
        return par;
    }

    private static void Firmas(Section sec, (string Rol, string Linea1, string Linea2) izq, (string Rol, string Linea1, string Linea2) der)
    {
        var tabla = sec.AddTable();
        tabla.Borders.Width = 0;
        tabla.AddColumn("7.2cm");
        tabla.AddColumn("1.6cm");
        tabla.AddColumn("7.2cm");

        var espacio = tabla.AddRow();
        espacio.Height = "1.5cm";
        espacio.HeightRule = RowHeightRule.Exactly;
        espacio.KeepWith = 1;

        var fila = tabla.AddRow();
        foreach (var (col, datos) in new[] { (0, izq), (2, der) })
        {
            var celda = fila.Cells[col];
            celda.Borders.Top.Width = 0.75;
            var p1 = celda.AddParagraph(datos.Rol);
            p1.Format.Alignment = ParagraphAlignment.Center;
            p1.Format.Font.Bold = true;
            p1.Format.SpaceAfter = "1pt";
            var p2 = celda.AddParagraph(datos.Linea1);
            p2.Format.Alignment = ParagraphAlignment.Center;
            p2.Format.Font.Size = 10;
            p2.Format.SpaceAfter = "1pt";
            var p3 = celda.AddParagraph(datos.Linea2);
            p3.Format.Alignment = ParagraphAlignment.Center;
            p3.Format.Font.Size = 10;
            p3.Format.SpaceAfter = "0pt";
        }
    }

    private static string Dinero(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

    private static string FechaLarga(DateOnly d) => $"{d.Day} de {MesesEs[d.Month - 1]} de {d.Year}";

    private static string DiaEnLetras(int dia)
    {
        var texto = NumeroALetras.Entero(dia).ToLowerInvariant();
        if (texto.EndsWith("veintiuno", StringComparison.Ordinal)) return texto[..^9] + "veintiún";
        return texto.EndsWith("uno", StringComparison.Ordinal) ? texto[..^3] + "un" : texto;
    }

    private static string PorcentajeEnLetras(decimal pct)
    {
        var texto = pct.ToString("0.##", CultureInfo.InvariantCulture);
        return pct == Math.Truncate(pct)
            ? $"{NumeroALetras.Entero((long)pct).ToLowerInvariant()} por ciento ({texto}%)"
            : $"{texto}% (por ciento)";
    }
}
