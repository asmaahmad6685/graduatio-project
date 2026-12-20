using graduatio_project.Data;
using Microsoft.EntityFrameworkCore;

namespace graduatio_project.Services;

// Shared overlap check for every appointment write (patient, center and admin).
public static class AppointmentConflictRules
{
    public sealed record Conflict(string Code, string Message);

    // Cancelled and Rejected appointments release their time. Every other status
    // (Pending, Confirmed and Completed legacy rows) occupies [StartDateTime, EndDateTime).
    public static async Task<Conflict?> FindAsync(
        ApplicationDbContext context,
        int patientId,
        int therapistId,
        DateTime start,
        DateTime end,
        int? excludingAppointmentId = null)
    {
        if (end <= start)
        {
            return new Conflict("invalid_time", "EndDateTime must be after StartDateTime.");
        }

        var overlaps = await context.Appointments.AsNoTracking()
            .Where(a => (excludingAppointmentId == null || a.AppointmentId != excludingAppointmentId.Value)
                && a.Status.ToUpper() != "CANCELLED"
                && a.Status.ToUpper() != "REJECTED"
                && a.StartDateTime < end
                && start < a.EndDateTime)
            .Select(a => new { a.PatientId, a.TherapistId })
            .ToListAsync();

        if (overlaps.Any(a => a.TherapistId == therapistId))
        {
            return new Conflict("slot_unavailable",
                "This therapist already has an appointment that overlaps this time.");
        }

        if (overlaps.Any(a => a.PatientId == patientId))
        {
            return new Conflict("patient_conflict",
                "This patient already has an appointment that overlaps this time.");
        }

        return null;
    }
}
