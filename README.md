# RolePath

A job application tracker for managing opportunities, recruitment stages, interviews and follow-ups.  

## Migrations

Run from solution root:

```bash
dotnet ef migrations add InitialCreate --project src/RolePath.Infrastructure --startup-project src/RolePath.Api --context ApplicationDbContext --output-dir Persistence/Migrations
```

RolePath.Api is the designated application for database migration management for now.

```bash
dotnet ef database update --project src/RolePath.Infrastructure --startup-project src/RolePath.Api
```

API User ID: 441f4b55-ceea-446f-ab2c-5c3ff0e467a5

### Tests to implement  
   
I'd organise the tests around the service's five operations.  

|Operation|	Important scenarios|
|---|---|
|GetAllAsync|	Returns only the authenticated user's companies|
|GetByIdAsync|	Returns an owned company; returns null for missing or another user's company|
|CreateAsync|	Persists correct values, trims and normalises names, rejects duplicates|
|UpdateAsync|	Updates fields and timestamps, enforces ownership, rejects duplicate names|
|DeleteAsync|	Deletes an unreferenced company, rejects deletion when applications exist, enforces ownership|

There are three additional cases worth explicitly covering:
- Different users can create companies with the same name.
- The database unique constraint prevents duplicate normalised names, independently of the service's duplicate check.
- Renaming a company doesn't affect its associated job applications.


2. SQLite in-memory integration tests in RolePath.IntegrationTests
- Creating, retrieving, updating and deleting companies.
- Duplicate-name enforcement, including case and whitespace differences.
- User ownership and cross-user isolation.
- Preventing deletion of companies with associated job applications.
- Correct name normalisation and timestamps.
  We should also verify that different users can create companies with the same name.