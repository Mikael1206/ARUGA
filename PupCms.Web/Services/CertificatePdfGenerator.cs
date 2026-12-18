using System.Globalization;
using System.Text;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public static class CertificatePdfGenerator
{
    public static byte[] Generate(CertificatePrintViewModel certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        var yearWord = YearLevelToWord(certificate.YearLevel);
        var studentDescriptor = string.IsNullOrEmpty(yearWord)
            ? certificate.Program
            : $"{yearWord}-year {certificate.Program}";
        var remarksText = string.IsNullOrWhiteSpace(certificate.Remarks) || certificate.Remarks == "None"
            ? "None"
            : certificate.Remarks;

        return GenerateParagraphCertificatePdf(
            certificate.ReferenceNo,
            certificate.PatientName,
            studentDescriptor,
            certificate.College,
            certificate.IdNumber,
            certificate.ExcusedFrom,
            certificate.ExcusedTo,
            remarksText,
            certificate.IssuedDate,
            certificate.IssuingClinician);
    }

    private static string YearLevelToWord(int yearLevel) => yearLevel switch
    {
        1 => "first",
        2 => "second",
        3 => "third",
        4 => "fourth",
        5 => "fifth",
        6 => "sixth",
        7 => "seventh",
        8 => "eighth",
        _ => string.Empty
    };

    private static string FormatExcusedDates(DateTime from, DateTime to)
    {
        if (from.Date == to.Date)
        {
            return from.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        }

        if (from.Year == to.Year)
        {
            return from.ToString("MMMM d", CultureInfo.InvariantCulture) + "\u2013" + to.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        }

        return from.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture) + " \u2013 " + to.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
    }

    private static byte[] GenerateParagraphCertificatePdf(
        string referenceNo,
        string patientName,
        string studentDescriptor,
        string college,
        string idNumber,
        DateTime excusedFrom,
        DateTime excusedTo,
        string remarksText,
        DateTime issuedDate,
        string issuingClinician)
    {
        var content = new StringBuilder();

        // Page background
        content.Append("q 0.953 0.973 0.969 rg 0 0 595 842 re f Q\n");

        // White card with rounded corners
        content.Append("q 1 1 1 rg 0.843 0.894 0.886 RG 1 w "
            + "60 65 m 535 65 l 541.627 65 547 70.373 547 77 c "
            + "547 765 l 547 771.627 541.627 777 535 777 c "
            + "60 777 l 53.373 777 48 771.627 48 765 c "
            + "48 77 l 48 70.373 53.373 65 60 65 c h B Q\n");

        // Header text color
        content.Append("0.098 0.2 0.227 rg\n");

        // University header
        AppendText(content, "F2", 14, 78, 740, "Polytechnic University of the Philippines \u2013 Manila.");
        AppendText(content, "F1", 9, 78, 720, "Medical Services");

        // Horizontal rule
        content.Append("0.843 0.894 0.886 RG 78 708 m 517 708 l S\n");

        // Title
        AppendText(content, "F2", 18, 78, 685, "Medical certificate");

        // Reference number
        AppendText(content, "F1", 8, 78, 668, "Reference no. " + referenceNo);

        // Certificate paragraph
        var paraY = 640f;
        var paraX = 78f;

        var excusedDates = FormatExcusedDates(excusedFrom, excusedTo);
        var fullParagraph = $"This is to certify that {patientName}, a {studentDescriptor} student from {college} (ID no. {idNumber}), was seen at the PUP clinic. The student is advised to rest and is excused from classes {excusedDates}.";

        var wrappedLines = WrapParagraphText(ToPdfText(fullParagraph), 85);

        for (var i = 0; i < wrappedLines.Count; i++)
        {
            AppendText(content, "F1", 9, paraX, paraY - i * 13, wrappedLines[i]);
        }

        var afterParagraphY = paraY - wrappedLines.Count * 13 - 10;

        // Remarks — wrapped like the printable view so long remarks stay
        // inside the certificate card
        AppendText(content, "F2", 9, paraX, afterParagraphY, "Remarks:");
        var remarkLines = WrapDetailsText(ToPdfText(remarksText), 85);
        for (var i = 0; i < remarkLines.Count; i++)
        {
            AppendText(content, "F1", 9, paraX + 60, afterParagraphY - i * 13, remarkLines[i]);
        }

        var afterRemarksY = afterParagraphY - (remarkLines.Count - 1) * 13 - 20;

        // Issued date
        AppendText(content, "F1", 9, paraX, afterRemarksY, "Issued on " + issuedDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture));

        // Signature line
        var sigY = afterRemarksY - 35;
        content.Append("0.098 0.2 0.227 RG 1 w ");
        content.Append($"{paraX} {sigY} m {paraX + 120} {sigY} l S\n");

        // Clinician name and label
        AppendText(content, "F2", 9, paraX, sigY - 12, issuingClinician);
        AppendText(content, "F1", 8, paraX, sigY - 24, "Issuing clinician");

        // Footer disclaimer
        AppendText(content, "F1", 8, paraX, 100, "This certificate does not state a diagnosis.");

        return CreateSinglePagePdf(content.ToString());
    }

    private static List<string> WrapParagraphText(string text, int maximumLength)
    {
        var result = new List<string>();
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var currentLine = new StringBuilder();

        foreach (var word in words)
        {
            if (currentLine.Length > 0 && currentLine.Length + word.Length + 1 > maximumLength)
            {
                result.Add(currentLine.ToString());
                currentLine.Clear();
            }

            if (currentLine.Length > 0)
            {
                currentLine.Append(' ');
            }

            currentLine.Append(word);
        }

        if (currentLine.Length > 0)
        {
            result.Add(currentLine.ToString());
        }

        return result.Count == 0 ? [text] : result;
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