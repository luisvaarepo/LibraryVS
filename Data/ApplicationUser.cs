using System;
using Microsoft.AspNetCore.Identity;

namespace LibraryValsoft.Data;

/// <summary>
/// Represents an application user account, extending ASP.NET Core Identity with soft-delete metadata.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Indicates whether this user is soft-deleted and hidden from normal queries.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// UTC time when the user was soft-deleted, if applicable.
    /// </summary>
    public DateTime? DeletedAt { get; set; }
}
