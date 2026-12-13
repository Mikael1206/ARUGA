using System.Globalization;
using System.Text;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public static class CertificatePdfGenerator
{
    public static byte[] Generate(CertificatePrintViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        return GenerateStyledCertificatePdf(
            certificate.ReferenceNo,
            certificate.PatientName,
            certificate.YearLevel,
            certificate.Remarks ?? "None",
            certificate.IssuingClinician,
            certificate.IssuedDate,
            certificate.ExcusedFrom,
            certificate.ExcusedTo,
            [
                ("ID number", certificate.IdNumber),
                ("College", certificate.College),
                ("Program", certificate.Program)
            ],
            valueFontSize: 9);
    }

    public static byte[] Generate(StudentCertificateDetailsViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        return GenerateStyledCertificatePdf(
            certificate.ReferenceNo,
            certificate.StudentName,
            certificate.YearLevel,
            certificate.Remarks,
            certificate.IssuingClinician,
            certificate.IssuedDate,
            certificate.ExcusedFrom,
            certificate.ExcusedTo,
            []);
    }

    private static byte[] GenerateStyledCertificatePdf(
        string referenceNo,
        string studentName,
        int yearLevel,
        string remarks,
        string issuingClinician,
        DateTime issuedDate,
        DateTime excusedFrom,
        DateTime excusedTo,
        IEnumerable<(string Label, string Value)> additionalFields,
        int valueFontSize = 11)
    {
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
        AppendField(content, "Reference Number", referenceNo, ref y, valueFontSize);
        AppendField(content, "Student Name", studentName, ref y, valueFontSize);
        AppendField(content, "Year Level", yearLevel.ToString(CultureInfo.InvariantCulture), ref y, valueFontSize);
        foreach (var (label, value) in additionalFields)
        {
            AppendField(content, label, value, ref y, valueFontSize);
        }

        AppendField(content, "Remarks", remarks, ref y, valueFontSize);
        AppendField(content, "Issuing Clinician", issuingClinician, ref y, valueFontSize);
        AppendField(content, "Issued Date", issuedDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), ref y, valueFontSize);
        AppendField(content, "Excused From", excusedFrom.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), ref y, valueFontSize);
        AppendField(content, "Excused To", excusedTo.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), ref y, valueFontSize);

        return CreateSinglePagePdf(content.ToString());
    }

    public static string CreateFileName(CertificatePrintViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        var reference = SanitizeFileNamePart(certificate.ReferenceNo);
        return $"Medical-Certificate-{(reference.Length > 0 ? reference : "Certificate")}.pdf";
    }

    public static string CreateFileName(StudentCertificateDetailsViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        var reference = SanitizeFileNamePart(ToPdfText(certificate.ReferenceNo));
        return $"Medical-Certificate-{(reference.Length > 0 ? reference : "Certificate")}.pdf";
    }

    private static void AppendField(
        StringBuilder content,
        string label,
        string value,
        ref float y,
        int valueFontSize = 11)
    {
        var lines = WrapDetailsText(ToPdfText(string.IsNullOrWhiteSpace(value) ? "None" : value), 62);
        AppendText(content, "F2", 9, 78, y, label);
        for (var index = 0; index < lines.Count; index++)
        {
            AppendText(content, "F1", valueFontSize, 205, y - index * 11, lines[index]);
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