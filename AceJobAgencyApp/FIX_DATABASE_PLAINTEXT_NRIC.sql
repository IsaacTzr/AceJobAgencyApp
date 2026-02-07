-- ========================================
-- FIX PLAINTEXT NRIC DATA
-- ========================================

-- Step 1: Check for plaintext NRICs
SELECT 
    Email,
    EncryptedNRIC,
    LEN(EncryptedNRIC) AS Length,
    CASE 
        WHEN EncryptedNRIC LIKE 'S%' OR EncryptedNRIC LIKE 'T%' THEN '? PLAINTEXT - NEEDS FIX'
        WHEN LEN(EncryptedNRIC) < 20 THEN '? TOO SHORT - NEEDS FIX'
        WHEN EncryptedNRIC IS NULL THEN '?? NULL'
        ELSE '? Encrypted OK'
    END AS Status
FROM AspNetUsers
WHERE EncryptedNRIC IS NOT NULL
ORDER BY Status DESC;

-- Step 2: Count issues
SELECT 
    CASE 
        WHEN EncryptedNRIC LIKE 'S%' OR EncryptedNRIC LIKE 'T%' THEN 'Plaintext'
        WHEN LEN(EncryptedNRIC) < 20 THEN 'Too Short'
        ELSE 'Encrypted'
    END AS Status,
    COUNT(*) AS Count
FROM AspNetUsers
WHERE EncryptedNRIC IS NOT NULL
GROUP BY 
    CASE 
        WHEN EncryptedNRIC LIKE 'S%' OR EncryptedNRIC LIKE 'T%' THEN 'Plaintext'
        WHEN LEN(EncryptedNRIC) < 20 THEN 'Too Short'
        ELSE 'Encrypted'
    END;

-- ========================================
-- OPTION 1: DELETE ALL TEST DATA (Recommended for Testing)
-- ========================================
-- CAUTION: This will delete ALL users and related data!
-- Only use if you're in testing/development phase

/*
BEGIN TRANSACTION;

-- Delete in correct order to avoid foreign key violations
DELETE FROM ErrorLogs;
DELETE FROM AuditLogs;
DELETE FROM PasswordHistories;
DELETE FROM UserSessions;
DELETE FROM AspNetUserRoles;
DELETE FROM AspNetUserClaims;
DELETE FROM AspNetUserLogins;
DELETE FROM AspNetUserTokens;
DELETE FROM AspNetUsers;

-- Verify deletion
SELECT 'Users Deleted' AS Status, COUNT(*) AS RemainingCount FROM AspNetUsers;

-- If everything looks good:
COMMIT;
-- If you want to undo:
-- ROLLBACK;
*/

-- ========================================
-- OPTION 2: BACKUP DATA BEFORE DELETION
-- ========================================
-- Create backup tables before deletion

/*
-- Create backup
SELECT * INTO AspNetUsers_Backup FROM AspNetUsers;
SELECT * INTO UserSessions_Backup FROM UserSessions;
SELECT * INTO AuditLogs_Backup FROM AuditLogs;

-- Then run deletion from Option 1

-- To restore if needed:
-- INSERT INTO AspNetUsers SELECT * FROM AspNetUsers_Backup;
*/

-- ========================================
-- VERIFICATION QUERIES
-- ========================================

-- Check if any users remain
SELECT COUNT(*) AS TotalUsers FROM AspNetUsers;

-- Check if related tables are empty
SELECT 
    'AspNetUsers' AS TableName, 
    COUNT(*) AS RowCount 
FROM AspNetUsers
UNION ALL
SELECT 'UserSessions', COUNT(*) FROM UserSessions
UNION ALL
SELECT 'AuditLogs', COUNT(*) FROM AuditLogs
UNION ALL
SELECT 'PasswordHistories', COUNT(*) FROM PasswordHistories
UNION ALL
SELECT 'ErrorLogs', COUNT(*) FROM ErrorLogs;

-- ========================================
-- AFTER RE-REGISTRATION: VERIFY ENCRYPTION
-- ========================================

-- After registering new users, run this to verify encryption works
SELECT 
    Email,
    LEFT(EncryptedNRIC, 30) AS EncryptedNRIC_Preview,
    LEN(EncryptedNRIC) AS Length,
    CASE 
        WHEN LEN(EncryptedNRIC) >= 50 THEN '? Properly Encrypted'
        WHEN LEN(EncryptedNRIC) < 20 THEN '? NOT ENCRYPTED!'
        ELSE '?? Check Manually'
    END AS Status
FROM AspNetUsers
WHERE EncryptedNRIC IS NOT NULL;
