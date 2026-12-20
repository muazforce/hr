ALTER TABLE "Users"
ADD COLUMN IF NOT EXISTS "DepartmentID" UUID REFERENCES "Department"("DepartmentID") ON DELETE SET NULL;

UPDATE "Users" SET "Role" = 'SuperAdmin' WHERE "Role" = 'Admin';

SELECT "Username", "Role", "DepartmentID" FROM "Users";
