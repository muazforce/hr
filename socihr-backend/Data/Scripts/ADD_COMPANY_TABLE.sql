CREATE TABLE IF NOT EXISTS "Company" (
    "CompanyID" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CompanyName" TEXT NOT NULL,
    "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

INSERT INTO "Company" ("CompanyName") VALUES
    ('Syarikat Alpha'),
    ('Syarikat Beta'),
    ('Syarikat Gamma'),
    ('Syarikat Delta')
ON CONFLICT DO NOTHING;

ALTER TABLE "SessionPost"
    ADD COLUMN IF NOT EXISTS "CompanyID" UUID NULL REFERENCES "Company"("CompanyID") ON DELETE SET NULL;

CREATE INDEX IF NOT EXISTS "idx_sessionpost_companyid" ON "SessionPost"("CompanyID");
