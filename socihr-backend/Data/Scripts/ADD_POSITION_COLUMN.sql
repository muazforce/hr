ALTER TABLE "Staff" ADD COLUMN IF NOT EXISTS "Position" TEXT;

SELECT column_name, data_type 
FROM information_schema.columns 
WHERE table_name = 'Staff' AND column_name = 'Position';
