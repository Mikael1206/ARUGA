using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using PupCms.Web.Messages;

namespace PupCms.Web.ViewModels;

public abstract class VisitFormViewModel : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int PatientId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Visit date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Visit date")]
    public DateTime? VisitDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Complaint is required.")]
    [StringLength(500, ErrorMessage = "Complaint cannot exceed 500 characters.")]
    public string Complaint { get; set; } = string.Empty;

    [Required(ErrorMessage = "Temperature is required.")]
    [Range(typeof(decimal), "30", "45", ErrorMessage = "Temperature must be between 30 and 45 degrees Celsius.")]
    [Display(Name = "Temperature (°C)")]
    public decimal? Temperature { get; set; }

    [Required(ErrorMessage = "Blood pressure is required.")]
    [RegularExpression(@"^\d{2,3}/\d{2,3}$", ErrorMessage = "Enter blood pressure as systolic/diastolic, for example 120/80.")]
    [Display(Name = "Blood pressure")]
    public string BloodPressure { get; set; } = string.Empty;

    [Required(ErrorMessage = "Pulse rate is required.")]
    [Range(30, 220, ErrorMessage = "Pulse rate must be between 30 and 220 beats per minute.")]
    [Display(Name = "Pulse rate (bpm)")]
    public int? PulseRate { get; set; }

    [Required(ErrorMessage = "Assessment is required.")]
    [StringLength(1000, ErrorMessage = "Assessment cannot exceed 1000 characters.")]
    public string Assessment { get; set; } = string.Empty;

    [Required(ErrorMessage = "Action taken is required.")]
    [StringLength(1000, ErrorMessage = "Action taken cannot exceed 1000 characters.")]
    [Display(Name = "Action taken")]
    public string ActionTaken { get; set; } = string.Empty;

    public List<DispensedMedicineViewModel> DispensedMedicines { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> MedicineOptions { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DispensedMedicines is null)
        {
            yield break;
        }

        for (var index = 0; index < DispensedMedicines.Count; index++)
        {
            var item = DispensedMedicines[index];
            if (item.MedicineId is null && item.Quantity is null)
            {
                continue;
            }

            var medicineField = $"{nameof(DispensedMedicines)}[{index}].{nameof(item.MedicineId)}";
            var quantityField = $"{nameof(DispensedMedicines)}[{index}].{nameof(item.Quantity)}";

            if (item.MedicineId is null or <= 0)
            {
                yield return new ValidationResult(DispensingMessages.ChooseMedicine, [medicineField]);
            }

            if (item.Quantity is null)
            {
                yield return new ValidationResult(DispensingMessages.EnterQuantity, [quantityField]);
            }
            else if (item.Quantity <= 0)
            {
                yield return new ValidationResult(DispensingMessages.PositiveQuantity, [quantityField]);
            }
        }
    }
}
