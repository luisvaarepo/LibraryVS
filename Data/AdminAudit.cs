using System;

namespace LibraryValsoft.Data
{
    /// <summary>
    /// Stores a readable history record whenever a librarian performs sensitive user-management actions.
    /// </summary>
    public class AdminAudit
    {
        /// <summary>
        /// Unique numeric identifier for this audit entry.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Friendly action name, for example: DeleteUser, EditUser, or RestoreUser.
        /// </summary>
        public string Action { get; set; } = default!;

        /// <summary>
        /// User ID of the person who performed the action.
        /// </summary>
        public string PerformedById { get; set; } = default!;

        /// <summary>
        /// Username of the person who performed the action, captured for easier reading.
        /// </summary>
        public string? PerformedByUserName { get; set; }

        /// <summary>
        /// User ID of the account that was affected.
        /// </summary>
        public string TargetUserId { get; set; } = default!;

        /// <summary>
        /// Username of the affected account, captured for easier reading.
        /// </summary>
        public string? TargetUserName { get; set; }

        /// <summary>
        /// UTC timestamp indicating when the action occurred.
        /// </summary>
        public DateTime TimestampUtc { get; set; }

        /// <summary>
        /// Optional extra details to explain what changed.
        /// </summary>
        public string? Details { get; set; }
    }
}
