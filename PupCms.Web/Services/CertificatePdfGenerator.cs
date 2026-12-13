using System.Globalization;
using System.Text;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public static class CertificatePdfGenerator
{
    private const int LinesPerPage = 42;
    private const int MaximumLineLength = 88;

    public static byte[] Generate(CertificatePrintViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        var lines = new List<string>
        {
            "Medical Certificate",
            $"Reference no. {certificate.ReferenceNo}",
            string.Empty,
            "This is to certify that",
            certificate.PatientName,
            string.Empty,
            $"ID number {certificate.IdNumber}",
            $"College {certificate.College}",
            $"Program {certificate.Program}",
            $"Excused from {certificate.ExcusedFrom.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}",
            $"Excused to {certificate.ExcusedTo.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}",
            $"Date issued {certificate.IssuedDate.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}"
        };

        if (!string.IsNullOrWhiteSpace(certificate.Remarks))
        {
            lines.Add($"Remarks {certificate.Remarks}");
        }

        lines.Add(string.Empty);
        lines.Add(certificate.IssuingClinician);
        lines.Add("Issuing clinician");

        var pages = lines
            .Select(ToPdfText)
            .SelectMany(WrapText)
            .Chunk(LinesPerPage)
            .Select(pageLines => pageLines.ToArray())
            .ToArray();

        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            string.Empty,
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"
        };
        var pageObjectNumbers = new List<int>();

        foreach (var pageLines in pages)
        {
            var pageObjectNumber = objects.Count + 1;
            var contentObjectNumber = pageObjectNumber + 1;
            pageObjectNumbers.Add(pageObjectNumber);

            var content = new StringBuilder("BT\n/F1 12 Tf\n50 750 Td\n");
            foreach (var line in pageLines)
            {
                content.Append('(')
                    .Append(EscapePdfString(line))
                    .Append(") Tj\n0 -17 Td\n");
            }

            content.Append("ET");
            var contentBytes = Encoding.ASCII.GetBytes(content.ToString());
            objects.Add(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] "
                + $"/Resources << /Font << /F1 3 0 R >> >> /Contents {contentObjectNumber} 0 R >>");
            objects.Add(
                $"<< /Length {contentBytes.Length} >>\nstream\n"
                + Encoding.ASCII.GetString(contentBytes)
                + "\nendstream");
        }

        objects[1] =
            $"<< /Type /Pages /Kids [{string.Join(" ", pageObjectNumbers.Select(number => $"{number} 0 R"))}] "
            + $"/Count {pageObjectNumbers.Count} >>";

        var document = new StringBuilder("%PDF-1.4\n");
        var objectOffsets = new List<int> { 0 };
        for (var index = 0; index < objects.Count; index++)
        {
            objectOffsets.Add(document.Length);
            document.Append(index + 1)
                .Append(" 0 obj\n")
                .Append(objects[index])
                .Append("\nendobj\n");
        }

        var crossReferenceOffset = document.Length;
        document.Append("xref\n0 ")
            .Append(objects.Count + 1)
            .Append("\n0000000000 65535 f \n");
        for (var index = 1; index < objectOffsets.Count; index++)
        {
            document.Append(objectOffsets[index].ToString("D10", CultureInfo.InvariantCulture))
                .Append(" 00000 n \n");
        }

        document.Append("trailer\n<< /Size ")
            .Append(objects.Count + 1)
            .Append(" /Root 1 0 R >>\nstartxref\n")
            .Append(crossReferenceOffset)
            .Append("\n%%EOF");

        return Encoding.ASCII.GetBytes(document.ToString());
    }

    public static byte[] Generate(StudentCertificateDetailsViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        var content = new StringBuilder()
            .Append("q 0.953 0.973 0.969 rg 0 0 595 842 re f Q\n")
            .Append("q 1 1 1 rg 0.843 0.894 0.886 RG 1 w "
                + "60 65 m 535 65 l 541.627 65 547 70.373 547 77 c "
                + "547 765 l 547 771.627 541.627 777 535 777 c "
                + "60 777 l 53.373 777 48 771.627 48 765 c "
                + "48 77 l 48 70.373 53.373 65 60 65 c h B Q\n")
            .Append("0.098 0.2 0.227 rg\n");
        AppendText(content, "F2", 20, 78, 735, "Medical certificate");
        AppendText(content, "F1", 10, 78, 710, "View the details of your medical certificate.");
        content.Append("0.843 0.894 0.886 RG 78 693 m 517 693 l S\n");

        var y = 665f;
        AppendField(content, "Reference Number", certificate.ReferenceNo, ref y);
        AppendField(content, "Student Name", certificate.StudentName, ref y);
        AppendField(content, "Year Level", certificate.YearLevel.ToString(CultureInfo.InvariantCulture), ref y);
        AppendField(content, "Remarks", certificate.Remarks, ref y);
        AppendField(content, "Issuing Clinician", certificate.IssuingClinician, ref y);
        AppendField(content, "Issued Date", certificate.IssuedDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), ref y);
        AppendField(content, "Excused From", certificate.ExcusedFrom.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), ref y);
        AppendField(content, "Excused To", certificate.ExcusedTo.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), ref y);

        return CreateSinglePagePdf(content.ToString());
    }

    public static string CreateFileName(CertificatePrintViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        var reference = SanitizeFileNamePart(certificate.ReferenceNo);
        var studentName = string.Join(
            "_",
            ToPdfText(certificate.PatientName)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(SanitizeFileNamePart)
                .Where(part => part.Length > 0));

        return $"{(reference.Length > 0 ? reference : "Certificate")}_{(studentName.Length > 0 ? studentName : "Student")}.pdf";
    }

    public static string CreateFileName(StudentCertificateDetailsViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        var reference = SanitizeFileNamePart(ToPdfText(certificate.ReferenceNo));
        return $"Medical-Certificate-{(reference.Length > 0 ? reference : "Certificate")}.pdf";
    }

    private static void AppendField(StringBuilder content, string label, string value, ref float y)
    {
        var lines = WrapDetailsText(ToPdfText(string.IsNullOrWhiteSpace(value) ? "None" : value), 62);
        AppendText(content, "F2", 9, 78, y, label);
        for (var index = 0; index < lines.Count; index++)
        {
            AppendText(content, "F1", 11, 205, y - index * 11, lines[index]);
        }

        y -= Math.Max(18, lines.Count * 11 + 2);
    }

    private static void AppendText(
        StringBuilder content,
        string font,
        int size,
        float x,
        float y,
        string text)
    {
        content.Append("BT /")
            .Append(font)
            .Append(' ')
            .Append(size.ToString(CultureInfo.InvariantCulture))
            .Append(" Tf ")
            .Append(x.ToString("0.##", CultureInfo.InvariantCulture))
            .Append(' ')
            .Append(y.ToString("0.##", CultureInfo.InvariantCulture))
            .Append(" Td (")
            .Append(EscapePdfString(text))
            .Append(") Tj ET\n");
    }

    private static List<string> WrapDetailsText(string text, int maximumLength)
    {
        var result = new List<string>();
        foreach (var paragraph in text.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n'))
        {
            var line = new StringBuilder();
            foreach (var word in paragraph.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                if (word.Length > maximumLength)
                {
                    if (line.Length > 0)
                    {
                        result.Add(line.ToString());
                        line.Clear();
                    }

                    for (var offset = 0; offset < word.Length; offset += maximumLength)
                    {
                        result.Add(word.Substring(offset, Math.Min(maximumLength, word.Length - offset)));
                    }

                    continue;
                }

                if (line.Length > 0 && line.Length + word.Length + 1 > maximumLength)
                {
                    result.Add(line.ToString());
                    line.Clear();
                }

                if (line.Length > 0)
                {
                    line.Append(' ');
                }

                line.Append(word);
            }

            if (line.Length > 0)
            {
                result.Add(line.ToString());
            }
            else if (paragraph.Length == 0)
            {
                result.Add(string.Empty);
            }
        }

        return result.Count == 0 ? [string.Empty] : result;
    }

    private static byte[] CreateSinglePagePdf(string pageContent)
    {
        var contentBytes = Encoding.ASCII.GetBytes(pageContent);
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [5 0 R] /Count 1 >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] "
                + "/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents 6 0 R >>",
            $"<< /Length {contentBytes.Length} >>\nstream\n"
                + Encoding.ASCII.GetString(contentBytes)
                + "\nendstream"
        };

        var document = new StringBuilder("%PDF-1.4\n");
        var objectOffsets = new List<int> { 0 };
        for (var index = 0; index < objects.Length; index++)
        {
            objectOffsets.Add(document.Length);
            document.Append(index + 1)
                .Append(" 0 obj\n")
                .Append(objects[index])
                .Append("\nendobj\n");
        }

        var crossReferenceOffset = document.Length;
        document.Append("xref\n0 ")
            .Append(objects.Length + 1)
            .Append("\n0000000000 65535 f \n");
        for (var index = 1; index < objectOffsets.Count; index++)
        {
            document.Append(objectOffsets[index].ToString("D10", CultureInfo.InvariantCulture))
                .Append(" 00000 n \n");
        }

        document.Append("trailer\n<< /Size ")
            .Append(objects.Length + 1)
            .Append(" /Root 1 0 R >>\nstartxref\n")
            .Append(crossReferenceOffset)
            .Append("\n%%EOF");

        return Encoding.ASCII.GetBytes(document.ToString());
    }

    private static IEnumerable<string> WrapText(string text)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var line = new StringBuilder();
        foreach (var word in words)
        {
            if (line.Length > 0 && line.Length + word.Length + 1 > MaximumLineLength)
            {
                yield return line.ToString();
                line.Clear();
            }

            if (line.Length > 0)
            {
                line.Append(' ');
            }

            line.Append(word);
        }

        if (line.Length > 0)
        {
            yield return line.ToString();
        }
    }

    private static string ToPdfText(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            result.Append(character is >= ' ' and <= '~' ? character : '?');
        }

        return result.ToString();
    }

    private static string SanitizeFileNamePart(string value) =>
        new string(value
            .Select(character => char.IsLetterOrDigit(character) || character is '-' or '_' or '.'
                ? character
                : '_')
            .ToArray())
        .Trim('_', '.', ' ');

    private static string EscapePdfString(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
}