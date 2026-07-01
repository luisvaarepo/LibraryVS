using System;
using Microsoft.AspNetCore.Identity;
namespace LibraryValsoft.Data;
// Add profile data for application users by adding properties to the ApplicationUser class
public class ApplicationUser : IdentityUser
{
    // Soft delete flag - when true the user is considered deleted and should be excluded from queries
    public bool IsDeleted { get; set; }

    // When the user was soft-deleted
    public DateTime? DeletedAt { get; set; }
}
