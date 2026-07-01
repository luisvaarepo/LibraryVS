# Copilot Instructions

## Project Guidelines				
- PROJECT_FEATURES: 
  - Implemented features: 
    - Identity roles: Librarian, Patron; 
    - Seeded admin user (config/env controlled seeding); 
    - Default registration assigns Patron role; 
    - Identity uses ApplicationUser; 
    - User management UI: 
      - Pages/Users/Index (pagination + search), 
      - Edit (profile and role editing for librarians), 
      - Delete (soft-delete confirmation), 
      - Deleted (list soft-deleted users + restore); 
    - Soft-deletion: ApplicationUser.IsDeleted, DeletedAt, global EF query filter; 
    - Audit trail: AdminAudit entity and DbSet, audits for Edit/Delete/Restore; 
    - Navigation updates: Users link visible only to Librarian; 
    - Package alignment and seeding config in appsettings; 
    - EF migrations required for schema changes. 
  - Use integer auto-increment values for database serials.
  - Prefer concise scalable seed definitions over verbose per-item variables when adding many records.
  - Prefer seed data to be expressed in extremely simple array-based or near one-line patterns; avoid helper variables like missingCopyCount in seeders intended to scale to hundreds of books.
  - Keep the existing seed structure and only make targeted fixes; when adjusting seed copy counts, preserve existing ISBNs and object layout and only change the Copies field to a random 1-10 BookCopy list.

Use this for future dev decisions.