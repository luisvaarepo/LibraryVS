# Copilot Instructions

## Project Guidelines				
- PROJECT_FEATURES: 
Implemented features 
— Identity roles: Librarian, Patron; 
seeded admin user (config/env controlled seeding); 
default registration assigns Patron role; 
Identity uses ApplicationUser; 
user management UI: 
     Pages/Users/Index (pagination + search), 
     Edit (profile and role editing for librarians), 
     Delete (soft-delete confirmation), 
     Deleted (list soft-deleted users + restore); 
     soft-deletion: ApplicationUser.IsDeleted, DeletedAt, global EF query filter; 
audit trail: AdminAudit entity and DbSet, audits for Edit/Delete/Restore; 
navigation updates: Users link visible only to Librarian; 
package alignment and seeding config in appsettings; 
EF migrations required for schema changes. 

Use this for future dev decisions.