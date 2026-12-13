namespace PupCms.Web.ViewModels;

public sealed class CertificatePrintViewModel
{
    public int PatientId { get; set; }
    public string ReferenceNo { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int YearLevel { get; set; }
    public string IdNumber { get; set; } = string.Empty;
    public string College { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;
    public DateTime IssuedDate { get; set; }
    public DateTime ExcusedFrom { get; set; }
    public DateTime ExcusedTo { get; set; }
    public string? Remarks { get; set; }
    public string IssuingClinician { get; set; } = string.Empty;
}
