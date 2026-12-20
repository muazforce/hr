DELETE FROM "AuditTrail" 
WHERE "EngagementID" IN (
    SELECT "EngagementID" FROM "Engagement" 
    WHERE "PostID" IN (
        SELECT "PostID" FROM "SessionPost" 
        WHERE "PlatformID" IN (
            SELECT "PlatformID" FROM "Platform" 
            WHERE "PlatformName" IN ('Twitter', 'LinkedIn')
        )
    )
);

DELETE FROM "Engagement" 
WHERE "PostID" IN (
    SELECT "PostID" FROM "SessionPost" 
    WHERE "PlatformID" IN (
        SELECT "PlatformID" FROM "Platform" 
        WHERE "PlatformName" IN ('Twitter', 'LinkedIn')
    )
);

DELETE FROM "SessionPost" 
WHERE "PlatformID" IN (
    SELECT "PlatformID" FROM "Platform" 
    WHERE "PlatformName" IN ('Twitter', 'LinkedIn')
);

DELETE FROM "Platform" 
WHERE "PlatformName" IN ('Twitter', 'LinkedIn');

SELECT 'Platforms' as table_name, COUNT(*) as count FROM "Platform"
UNION ALL
SELECT 'Posts', COUNT(*) FROM "SessionPost"
UNION ALL
SELECT 'Engagements', COUNT(*) FROM "Engagement"
UNION ALL
SELECT 'AuditTrail', COUNT(*) FROM "AuditTrail";

SELECT 
    p."PlatformName",
    COUNT(DISTINCT sp."PostID") as "TotalPosts",
    COUNT(DISTINCT e."EngagementID") as "TotalEngagements"
FROM "Platform" p
LEFT JOIN "SessionPost" sp ON p."PlatformID" = sp."PlatformID"
LEFT JOIN "Engagement" e ON sp."PostID" = e."PostID"
GROUP BY p."PlatformName"
ORDER BY p."PlatformName";

