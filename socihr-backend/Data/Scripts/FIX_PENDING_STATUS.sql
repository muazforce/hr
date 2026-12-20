SELECT 
    "Status",
    COUNT(*) as "Count"
FROM "Engagement"
GROUP BY "Status"
ORDER BY "Status";

UPDATE "Engagement"
SET "Status" = 'Missed'
WHERE "Status" = 'Pending';

SELECT 
    "Status",
    COUNT(*) as "Count"
FROM "Engagement"
GROUP BY "Status"
ORDER BY "Status";

