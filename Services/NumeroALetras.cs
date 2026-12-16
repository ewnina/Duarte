namespace PrestamoEspecial.Services;

public static class NumeroALetras
{
    private static readonly string[] Menores =
    [
        "", "UNO", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE", "DIEZ",
        "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISÉIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE",
        "VEINTE", "VEINTIUNO", "VEINTIDÓS", "VEINTITRÉS", "VEINTICUATRO", "VEINTICINCO",
        "VEINTISÉIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"
    ];

    private static readonly string[] Decenas =
        ["", "", "", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"];

    private static readonly string[] Centenas =
    [
        "", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS",
        "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"
    ];

    public static string Entero(long n)
    {
        if (n < 0 || n > 999_999_999) throw new ArgumentOutOfRangeException(nameof(n));
        if (n == 0) return "CERO";

        var partes = new List<string>();
        var millones = n / 1_000_000;
        var miles = n / 1000 % 1000;
        var resto = n % 1000;

        if (millones > 0)
            partes.Add(millones == 1 ? "UN MILLÓN" : Menor1000(millones, apocope: true) + " MILLONES");
        if (miles > 0)
            partes.Add(miles == 1 ? "MIL" : Menor1000(miles, apocope: true) + " MIL");
        if (resto > 0)
            partes.Add(Menor1000(resto, apocope: false));

        var texto = string.Join(" ", partes);
        return millones > 0 && miles == 0 && resto == 0 ? texto + " DE" : texto;
    }

    public static string Moneda(decimal monto, string nombreMoneda)
    {
        var redondeado = Math.Round(monto, 2, MidpointRounding.AwayFromZero);
        var entero = (long)Math.Truncate(redondeado);
        var centavos = (int)((redondeado - entero) * 100m);
        var unidad = entero == 1 && nombreMoneda.EndsWith("S", StringComparison.Ordinal)
            ? nombreMoneda[..^1]
            : nombreMoneda;
        return $"{Entero(entero)} {unidad} CON {centavos:00}/100";
    }

    private static string Menor1000(long n, bool apocope)
    {
        if (n == 100) return "CIEN";

        var partes = new List<string>();
        var c = (int)(n / 100);
        var r = (int)(n % 100);
        if (c > 0) partes.Add(Centenas[c]);

        if (r > 0)
        {
            if (r < 30) partes.Add(Menores[r]);
            else
            {
                var d = r / 10;
                var u = r % 10;
                partes.Add(u == 0 ? Decenas[d] : $"{Decenas[d]} Y {Menores[u]}");
            }
        }

        var texto = string.Join(" ", partes);
        if (apocope)
        {
            if (texto.EndsWith("VEINTIUNO", StringComparison.Ordinal)) texto = texto[..^9] + "VEINTIÚN";
            else if (texto.EndsWith("UNO", StringComparison.Ordinal)) texto = texto[..^3] + "UN";
        }
        return texto;
    }
}
