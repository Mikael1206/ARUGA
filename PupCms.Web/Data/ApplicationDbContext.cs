using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;

namespace PupCms.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<MedicineDispensed> MedicineDispensed => Set<MedicineDispensed>();
    public DbSet<MedicalCertificate> MedicalCertificates => Set<MedicalCertificate>();
    public DbSet<CertificateShare> CertificateShares => Set<CertificateShare>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Patient>().HasKey(patient => patient.PatientId);
        builder.Entity<Visit>().HasKey(visit => visit.VisitId);
        builder.Entity<FollowUp>().HasKey(followUp => followUp.FollowUpId);
        builder.Entity<Medicine>().HasKey(medicine => medicine.MedicineId);
        builder.Entity<MedicineDispensed>().HasKey(dispensed => dispensed.DispensedId);
        builder.Entity<MedicalCertificate>().HasKey(certificate => certificate.CertificateId);
        builder.Entity<CertificateShare>().HasKey(share => share.ShareId);
        builder.Entity<AuditLog>().HasKey(auditLog => auditLog.AuditLogId);

        builder.Entity<Patient>()
            .HasIndex(patient => patient.IdNumber)
            .IsUnique();

        builder.Entity<MedicalCertificate>()
            .HasIndex(certificate => certificate.ReferenceNo)
            .IsUnique();

        builder.Entity<Patient>()
            .HasOne(patient => patient.User)
            .WithMany()
            .HasForeignKey(patient => patient.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Visit>()
            .HasOne(visit => visit.Patient)
            .WithMany(patient => patient.Visits)
            .HasForeignKey(visit => visit.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Visit>()
            .HasOne(visit => visit.Clinician)
            .WithMany()
            .HasForeignKey(visit => visit.ClinicianId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Visit>()
            .Property(visit => visit.Temperature)
            .HasPrecision(4, 1);

        builder.Entity<FollowUp>()
            .HasOne(followUp => followUp.Visit)
            .WithMany(visit => visit.FollowUps)
            .HasForeignKey(followUp => followUp.VisitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FollowUp>()
            .HasOne(followUp => followUp.Patient)
            .WithMany(patient => patient.FollowUps)
            .HasForeignKey(followUp => followUp.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FollowUp>()
            .HasOne(followUp => followUp.AssignedClinician)
            .WithMany()
            .HasForeignKey(followUp => followUp.AssignedClinicianId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FollowUp>()
            .HasOne(followUp => followUp.PreviousFollowUp)
            .WithMany(followUp => followUp.RescheduledFollowUps)
            .HasForeignKey(followUp => followUp.PreviousFollowUpId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FollowUp>()
            .Property(followUp => followUp.Status)
            .HasDefaultValue(FollowUpStatus.Scheduled);
        builder.Entity<FollowUp>()
            .Property(followUp => followUp.Outcome)
            .HasDefaultValue(FollowUpOutcome.NotSet);

        builder.Entity<MedicineDispensed>()
            .HasOne(dispensed => dispensed.Visit)
            .WithMany(visit => visit.MedicinesDispensed)
            .HasForeignKey(dispensed => dispensed.VisitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MedicineDispensed>()
            .HasOne(dispensed => dispensed.Medicine)
            .WithMany(medicine => medicine.Dispensings)
            .HasForeignKey(dispensed => dispensed.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<MedicalCertificate>()
            .HasOne(certificate => certificate.Visit)
            .WithMany(visit => visit.MedicalCertificates)
            .HasForeignKey(certificate => certificate.VisitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MedicalCertificate>()
            .HasOne(certificate => certificate.Patient)
            .WithMany(patient => patient.MedicalCertificates)
            .HasForeignKey(certificate => certificate.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MedicalCertificate>()
            .HasOne(certificate => certificate.IssuedBy)
            .WithMany()
            .HasForeignKey(certificate => certificate.IssuedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CertificateShare>()
            .HasOne(share => share.Certificate)
            .WithMany(certificate => certificate.Shares)
            .HasForeignKey(share => share.CertificateId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CertificateShare>()
            .HasOne(share => share.Professor)
            .WithMany()
            .HasForeignKey(share => share.ProfessorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<AuditLog>()
            .HasOne(auditLog => auditLog.User)
            .WithMany()
            .HasForeignKey(auditLog => auditLog.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
