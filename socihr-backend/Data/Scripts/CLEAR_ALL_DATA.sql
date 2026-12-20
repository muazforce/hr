DELETE FROM "AuditTrail";

DELETE FROM "Engagement";

DELETE FROM "SessionPost";

DELETE FROM "MonitoringSession";

DELETE FROM "Staff";

DELETE FROM "Platform";

DELETE FROM "Users" WHERE "Username" != 'admin';

SELECT 'AuditTrail' as table_name, COUNT(*) as remaining_rows FROM "AuditTrail"
UNION ALL
SELECT 'Engagement', COUNT(*) FROM "Engagement"
UNION ALL
SELECT 'SessionPost', COUNT(*) FROM "SessionPost"
UNION ALL
SELECT 'MonitoringSession', COUNT(*) FROM "MonitoringSession"
UNION ALL
SELECT 'Staff', COUNT(*) FROM "Staff"
UNION ALL
SELECT 'Platform', COUNT(*) FROM "Platform"
UNION ALL
SELECT 'Users', COUNT(*) FROM "Users";

SELECT 'All dummy data cleared successfully! Admin user preserved.' as status;
