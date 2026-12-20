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

    public const string TituloPorDefecto = "PAGARÉ AUTÉNTICO NOTARIAL";

    public static readonly (string Nombre, string Descripcion)[] Variables =
    [
        ("DEUDOR", "Nombre del cliente, en mayúsculas"),
        ("DEUDOR_CEDULA", "Cédula del cliente (o una línea en blanco si no la tiene)"),
        ("DEUDOR_DIRECCION", "Dirección del cliente"),
        ("DEUDOR_TELEFONO", "Teléfono 1 del cliente"),
        ("DEUDOR_ESTADO_CIVIL", "Estado civil del cliente (o una línea en blanco)"),
        ("VEHICULO_TIPO", "Vehículo del cliente: tipo (o una línea en blanco)"),
        ("VEHICULO_MARCA", "Vehículo: marca"),
        ("VEHICULO_MODELO", "Vehículo: modelo"),
        ("VEHICULO_COLOR", "Vehículo: color"),
        ("VEHICULO_ANIO", "Vehículo: año"),
        ("VEHICULO_CHASIS", "Vehículo: chasis"),
        ("VEHICULO_PLACA", "Vehículo: placa y registro"),
        ("VEHICULO_MATRICULA", "Vehículo: matrícula"),
        ("ACREEDOR", "Nombre de la empresa, en mayúsculas"),
        ("ACREEDOR_RNC", "\", titular del RNC No. …\" si la empresa tiene RNC; si no, queda vacío"),
        ("ACREEDOR_DOMICILIO", "\", con domicilio en …\" si la empresa tiene dirección; si no, queda vacío"),
        ("REPRESENTANTE", "Representante de la empresa"),
        ("REPRESENTANTE_CEDULA", "Cédula del representante (o una línea en blanco si no está configurada)"),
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
        En la ciudad de Cotuí, provincia Sánchez Ramírez, República Dominicana, a los ______ días del mes de __________ del año dos mil __________ (__________). Por ante mí, **LIC. ANGEL HERIBERTO ALCANTARA ENCARNACION**, dominicano, mayor de edad, portador de la cédula de identidad y electoral No. 049-0015971-8, Notario Público, provisto de exequátur correspondiente para ejercer en este municipio, miembro activo del Colegio Dominicano de Notarios, registrado bajo la matrícula No. 6705, con estudio profesional abierto en el Apartamento 3, (Segundo Nivel), Plaza Jerez, Edificio 104, de la calle Enriquillo, del sector la Esperanza, de esta ciudad de Cotuí, Provincia Sánchez Ramírez, República Dominicana, encontrándome en mi despacho y en el regular ejercicio de mis funciones, **COMPARECIÓ LIBRE Y VOLUNTARIAMENTE**, asistido de los testigos instrumentales que serán nombrados al final del presente acto, el/la señor(a) **{{DEUDOR}}**, de nacionalidad __________________, mayor de edad, estado civil {{DEUDOR_ESTADO_CIVIL}}, provisto de la cédula de identidad y electoral No. {{DEUDOR_CEDULA}}, domiciliado/a y residente en {{DEUDOR_DIRECCION}}, teléfono {{DEUDOR_TELEFONO}}; y **ME HA DECLARADO** bajo la fe del juramento lo siguiente:

        **PRIMERO:** Que por medio del presente documento me ha manifestado bajo la fe del juramento que el motivo de su comparecencia por ante mí (Notario Público), es dejar establecido un documento auténtico, quien reconoce ser **DEUDOR/A**, de **{{ACREEDOR}}**{{ACREEDOR_RNC}}{{ACREEDOR_DOMICILIO}}, debidamente representada por su Representante Legal señor(a) **{{REPRESENTANTE}}**, dominicano/a, mayor de edad, portador(a) de la cédula de identidad y electoral No. {{REPRESENTANTE_CEDULA}}, por la suma de **{{MONTO_LETRAS}} ({{MONTO}})**, moneda nacional de curso legal, por concepto de préstamo personal, acordado entre las partes, valor que ha recibido a su entera satisfacción en fecha {{FECHA}}. Este préstamo no tiene fecha de vencimiento determinada: el capital será exigible a simple requerimiento de LA ACREEDORA, o cuando EL/LA DEUDOR/A decida cancelarlo, pudiendo realizar abonos al capital en cualquier momento. EL/LA DEUDOR/A pagará un interés de **{{INTERES}} mensual**, equivalente a **{{CUOTA_LETRAS}} ({{CUOTA}})** por mes, pagadero por mensualidades vencidas, el día **{{DIA_PAGO}}** de cada mes (o el último día del mes cuando éste no tuviere ese día). Mientras haya abonado menos del cincuenta por ciento (50%) del capital original, el interés mensual se mantendrá en la suma indicada; una vez que los abonos a capital alcancen el cincuenta por ciento (50%) del monto original, el interés mensual se reducirá al cincuenta por ciento (50%) de dicha suma hasta la total cancelación de la deuda. Todo pago se aplicará primero a los intereses vencidos y el excedente, si lo hubiere, al capital;

        **SEGUNDO:** Que el/la señor(a) **{{DEUDOR}}**, constituye y acepta que la firma de este acto está basada sobre un pagaré notarial en favor de **{{ACREEDOR}}**;

        **TERCERO:** El presente pagaré notarial quedará resuelto de pleno derecho y exigible en su totalidad de la deuda al beneficio del término, por la falta de pago de cualquiera de los intereses vencidos y dejados de pagar por EL/LA DEUDOR/A **{{DEUDOR}}**, quedando LA ACREEDORA **{{ACREEDOR}}**, debidamente representada por su Representante Legal **{{REPRESENTANTE}}**, en tiempo hábil para ejecutar el presente pagaré con todas sus consecuencias legales, sin previa gestión judicial o extrajudicial alguna sobre los bienes activos y pasivos de EL/LA DEUDOR/A, señor(a) **{{DEUDOR}}**;

        **CUARTO:** EL/LA DEUDOR/A, señor(a) **{{DEUDOR}}**, pone en garantía el vehículo que se describe a continuación:
        TIPO DE VEHÍCULO: {{VEHICULO_TIPO}}
        MARCA: {{VEHICULO_MARCA}}
        MODELO: {{VEHICULO_MODELO}}
        COLOR: {{VEHICULO_COLOR}}
        AÑO: {{VEHICULO_ANIO}}
        CHASIS NO.: {{VEHICULO_CHASIS}}
        PLACA Y REGISTRO NO.: {{VEHICULO_PLACA}}
        MATRÍCULA No.: {{VEHICULO_MATRICULA}}

        **QUINTO:** El/la DEUDOR/A, señor(a) **{{DEUDOR}}**, autoriza y faculta a LA ACREEDORA **{{ACREEDOR}}**, debidamente representada por su Representante Legal **{{REPRESENTANTE}}**, para que en caso de incumplimiento de este pagaré notarial pueda apropiarse de cualquier cantidad de dinero o cualesquiera otros muebles o inmuebles que se encuentren en manos de un tercero o en sus propias manos, para con los mismos cubrir el pago del capital, accesorios o derechos que nacieren de toda deuda vencida de este contrato;

        **SEXTO:** Las partes han decidido dar su consentimiento a fin de que este pagaré notarial tenga su condición de título ejecutivo con la misma fuerza que una sentencia judicial con autoridad de la cosa irrevocablemente juzgada, renunciando al fuero de domicilio y comprometiendo todos los bienes presentes y futuros para el cumplimiento del presente pagaré;

        **SÉPTIMO:** Para lo no estipulado en el presente pagaré notarial, las partes se remiten al derecho común;

        **OCTAVO:** EL/LA DEUDOR/A, señor(a) **{{DEUDOR}}**, acepta que para los fines y consecuencias legales del presente acto reconoce la operatividad del artículo 545 del Código de Procedimiento Civil de la República Dominicana;

        **NOVENO:** EL/LA DEUDOR/A, señor(a) **{{DEUDOR}}**, avala como buenos y válidos todos los ordinales señalados anteriormente, contentivos en las obligaciones contraídas con LA ACREEDORA **{{ACREEDOR}}**, debidamente representada por su Representante Legal **{{REPRESENTANTE}}**.

        **TRANSCRITO Y FIRMADO** en dos originales, en presencia de los testigos señores __________________________ y __________________________, dominicanos, mayores de edad, solteros, portadores de las cédulas de identidad y electoral Nos. __________________ y __________________, domiciliados y residentes en esta ciudad de Cotuí, Provincia Sánchez Ramírez, República Dominicana; testigos instrumentales requeridos al efecto, libres de tachas y excepciones que establece la ley, acto este al cual he dado lectura en alta voz en presencia de los comparecientes y testigos, quienes después de aprobarlo, lo han firmado ante mí y junto conmigo, considerándolo **BUENO Y VÁLIDO**, por la suma de **{{MONTO_LETRAS}} ({{MONTO}})**.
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
        sec.PageSetup.PageFormat = PageFormat.Legal;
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

        var sub = sec.AddParagraph("ACTO No. __________");
        sub.Format.Alignment = ParagraphAlignment.Left;
        sub.Format.Font.Size = 12;
        sub.Format.SpaceAfter = "14pt";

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
        Firmas(sec, (variables["REPRESENTANTE"],
            [$"En Representación de la COMPAÑÍA {variables["ACREEDOR"]}", "Acreedor/a"]), null);

        Firmas(sec, ("EL/LA DEUDOR/A", [cliente.Nombre, "Cédula No. " + cedulaDeudor]), null);

        if (cfg.PagareTestigos)
        {
            Firmas(sec,
                ("TESTIGO", ["Nombre: " + Linea[..16], "Cédula No. " + Linea]),
                ("TESTIGO", ["Nombre: " + Linea[..16], "Cédula No. " + Linea]));
        }

        if (cfg.PagareNotario)
            Firmas(sec, (NotarioNombre, ["Notario Público"]), null);

        var render = new PdfDocumentRenderer { Document = doc };
        render.RenderDocument();

        var fuente = new PdfSharp.Drawing.XFont("Times New Roman", 9);
        var paginas = render.PdfDocument.Pages;
        for (var i = 0; i < paginas.Count - 1; i++)
        {
            using var gfx = PdfSharp.Drawing.XGraphics.FromPdfPage(paginas[i]);
            var margen = PdfSharp.Drawing.XUnit.FromCentimeter(2.5).Point;
            var y = paginas[i].Height.Point - PdfSharp.Drawing.XUnit.FromCentimeter(1.25).Point - 19;
            gfx.DrawString("(Sigue al dorso)", fuente, PdfSharp.Drawing.XBrushes.Black,
                new PdfSharp.Drawing.XRect(margen, y, paginas[i].Width.Point - 2 * margen, 12),
                PdfSharp.Drawing.XStringFormats.TopRight);
        }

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
            ["DEUDOR_ESTADO_CIVIL"] = Dato(cliente.EstadoCivil, 18),
            ["VEHICULO_TIPO"] = Dato(cliente.VehiculoTipo),
            ["VEHICULO_MARCA"] = Dato(cliente.VehiculoMarca),
            ["VEHICULO_MODELO"] = Dato(cliente.VehiculoModelo),
            ["VEHICULO_COLOR"] = Dato(cliente.VehiculoColor),
            ["VEHICULO_ANIO"] = Dato(cliente.VehiculoAnio),
            ["VEHICULO_CHASIS"] = Dato(cliente.VehiculoChasis),
            ["VEHICULO_PLACA"] = Dato(cliente.VehiculoPlaca),
            ["VEHICULO_MATRICULA"] = Dato(cliente.VehiculoMatricula),
            ["ACREEDOR"] = cfg.Empresa.ToUpperInvariant(),
            ["ACREEDOR_RNC"] = string.IsNullOrWhiteSpace(cfg.Rnc) ? "" : $", titular del RNC No. {cfg.Rnc}",
            ["ACREEDOR_DOMICILIO"] = string.IsNullOrWhiteSpace(cfg.Direccion) ? "" : $", con domicilio en {cfg.Direccion}",
            ["REPRESENTANTE"] = string.IsNullOrWhiteSpace(cfg.Representante) ? Linea : cfg.Representante,
            ["REPRESENTANTE_CEDULA"] = string.IsNullOrWhiteSpace(cfg.RepresentanteCedula) ? Linea : cfg.RepresentanteCedula.Replace('-', '‑'),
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

    private static string Dato(string? valor, int largoLinea = 26) =>
        string.IsNullOrWhiteSpace(valor) ? new string('_', largoLinea) : valor.Trim();

    private static string Sustituir(string texto, Dictionary<string, string> variables) =>
        VariableRegex().Replace(texto, m => variables.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);

    private static Paragraph Parrafo(Section sec, string texto)
    {
        var par = sec.AddParagraph();
        var lineas = texto.Split('\n');
        if (lineas.Length > 1) par.Format.Alignment = ParagraphAlignment.Left;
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

    private const string NotarioNombre = "LIC. ANGEL HERIBERTO ALCANTARA ENCARNACION";

    // der == null: una sola firma centrada
    private static void Firmas(Section sec, (string Rol, string[] Lineas) izq, (string Rol, string[] Lineas)? der)
    {
        var tabla = sec.AddTable();
        tabla.Borders.Width = 0;
        if (der is null)
        {
            tabla.AddColumn("2.3cm");
            tabla.AddColumn("12cm");
            tabla.AddColumn("2.3cm");
        }
        else
        {
            tabla.AddColumn("7.2cm");
            tabla.AddColumn("1.6cm");
            tabla.AddColumn("7.2cm");
        }

        var espacio = tabla.AddRow();
        espacio.Height = "1.5cm";
        espacio.HeightRule = RowHeightRule.Exactly;
        espacio.KeepWith = 1;

        var fila = tabla.AddRow();
        var bloques = der is null ? new[] { (1, izq) } : [(0, izq), (2, der.Value)];
        foreach (var (col, datos) in bloques)
        {
            var celda = fila.Cells[col];
            celda.Borders.Top.Width = 0.75;
            var p1 = celda.AddParagraph(datos.Rol);
            p1.Format.Alignment = ParagraphAlignment.Center;
            p1.Format.Font.Bold = true;
            p1.Format.SpaceAfter = "1pt";
            foreach (var linea in datos.Lineas)
            {
                var p = celda.AddParagraph(linea);
                p.Format.Alignment = ParagraphAlignment.Center;
                p.Format.Font.Size = 10;
                p.Format.SpaceAfter = "1pt";
            }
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
