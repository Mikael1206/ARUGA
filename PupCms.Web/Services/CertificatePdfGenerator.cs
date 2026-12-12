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