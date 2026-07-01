using System;
namespace LibraryValsoft.Data
{
    public class AdminAudit
    {
        public int Id { get; set; }
        public string Action { get; set; } = default!; // e.g., "DeleteUser", "EditUser", "RestoreUser"
        public string PerformedById { get; set; } = default!;
        public string? PerformedByUserName { get; set; }
        public string TargetUserId { get; set; } = default!;
        public string? TargetUserName { get; set; }
        public DateTime TimestampUtc { get; set; }
        public string? Details { get; set; }
    }
}
