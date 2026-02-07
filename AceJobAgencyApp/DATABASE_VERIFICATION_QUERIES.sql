# ?? AUTOMATED DATABASE VERIFICATION SCRIPT

## This file contains SQL queries to verify your application after testing

---

## 1. USER REGISTRATION VERIFICATION

### Check All Users
```sql
SELECT 
    Id,
    Email,
    FirstName,
    LastName,
    Gender,
    DateOfBirth,
    EncryptedNRIC,
    ResumePath,
    PhotoPath,
    LastPasswordChangeDate,
    PasswordExpiryDate,
    MustChangePassword,
    EmailConfirmed,
    LockoutEnd
FROM AspNetUsers
ORDER BY Email;
```

**? Verify:**
- Email addresses are unique
- EncryptedNRIC is Base64 encrypted (NOT plaintext)
- ResumePath points to /uploads/resumes/{guid}.pdf
- PhotoPath points to /uploads/photos/{guid}.jpg (if uploaded)
- LastPasswordChangeDate is set
- PasswordExpiryDate is 90 days from LastPasswordChangeDate

### Check Password Hashing
```sql
SELECT TOP 5
    Email,
    PasswordHash,
    LEN(PasswordHash) AS HashLength
FROM AspNetUsers;
```

**? Verify:**
- PasswordHash starts with "AQAAAAEAACcQ..."
- HashLength > 100 characters
- Each user has unique hash (even with same password)

---

## 2. SESSION MANAGEMENT VERIFICATION

### Check Active Sessions
```sql
SELECT 
    u.Email,
    s.SessionId,
    s.IpAddress,
    s.UserAgent,
    s.CreatedAt,
    s.LastAccessedAt,
    s.ExpiresAt,
    s.IsActive,
    DATEDIFF(MINUTE, s.LastAccessedAt, GETUTCDATE()) AS MinutesSinceLastAccess,
    DATEDIFF(MINUTE, GETUTCDATE(), s.ExpiresAt) AS MinutesUntilExpiry
FROM UserSessions s
INNER JOIN AspNetUsers u ON s.UserId = u.Id
WHERE s.IsActive = 1
ORDER BY s.CreatedAt DESC;
```

**? Verify:**
- IsActive = 1 for logged-in users
- MinutesUntilExpiry should be ~20 minutes (or less if active)
- SessionId is GUID format
- IpAddress captured correctly

### Check Expired/Terminated Sessions
```sql
SELECT 
    u.Email,
    s.SessionId,
    s.CreatedAt,
    s.ExpiresAt,
    s.IsActive,
    CASE 
        WHEN s.ExpiresAt < GETUTCDATE() THEN 'Expired'
        WHEN s.IsActive = 0 THEN 'Terminated'
        ELSE 'Active'
    END AS Status
FROM UserSessions s
INNER JOIN AspNetUsers u ON s.UserId = u.Id
WHERE s.IsActive = 0
ORDER BY s.CreatedAt DESC;
```

**? Verify:**
- Logged out sessions have IsActive = 0
- Expired sessions cleaned up by background service

### Check Concurrent Sessions by User
```sql
SELECT 
    u.Email,
    COUNT(*) AS ActiveSessionCount,
    STRING_AGG(s.IpAddress, ', ') AS IpAddresses
FROM UserSessions s
INNER JOIN AspNetUsers u ON s.UserId = u.Id
WHERE s.IsActive = 1
GROUP BY u.Email
HAVING COUNT(*) > 1;
```

**? Verify:**
- Users with multiple logins show multiple sessions
- Different IP addresses or same IP (if testing locally)

---

## 3. AUDIT LOGGING VERIFICATION

### Check All Audit Logs (Last 50)
```sql
SELECT TOP 50
    u.Email,
    a.Action,
    a.Success,
    a.Details,
    a.IpAddress,
    a.Timestamp,
    DATEDIFF(MINUTE, a.Timestamp, GETUTCDATE()) AS MinutesAgo
FROM AuditLogs a
LEFT JOIN AspNetUsers u ON a.UserId = u.Id
ORDER BY a.Timestamp DESC;
```

**? Verify:**
- All actions logged (Registration, Login, Logout, PasswordChange)
- Success = 1 for successful actions, 0 for failed
- IpAddress captured (127.0.0.1 for local testing)
- Timestamp in UTC

### Check Registration Audits
```sql
SELECT 
    UserId,
    Action,
    Success,
    Details,
    IpAddress,
    Timestamp
FROM AuditLogs
WHERE Action LIKE 'Registration%'
ORDER BY Timestamp DESC;
```

**? Verify:**
- Registration-Success for each registered user
- Details contains email and reCAPTCHA score
- Registration-Failed for validation failures

### Check Login Audits
```sql
SELECT 
    u.Email,
    a.Action,
    a.Success,
    a.Details,
    a.IpAddress,
    a.Timestamp
FROM AuditLogs a
LEFT JOIN AspNetUsers u ON a.UserId = u.Id
WHERE a.Action LIKE 'Login%'
ORDER BY a.Timestamp DESC;
```

**? Verify:**
- Login-Success for successful logins
- Login-Failed for wrong password
- Login-LockedOut for lockout attempts
- Details contains reCAPTCHA score

### Check Password Change Audits
```sql
SELECT 
    u.Email,
    a.Action,
    a.Success,
    a.Details,
    a.Timestamp
FROM AuditLogs a
INNER JOIN AspNetUsers u ON a.UserId = u.Id
WHERE a.Action LIKE 'PasswordChange%'
ORDER BY a.Timestamp DESC;
```

**? Verify:**
- PasswordChange-Success for successful changes
- PasswordChange-MinAgeViolation for 24-hour violations
- PasswordChange-HistoryViolation for password reuse
- PasswordChange-ValidationFailed for weak passwords

### Audit Log Statistics
```sql
SELECT 
    Action,
    COUNT(*) AS Count,
    SUM(CASE WHEN Success = 1 THEN 1 ELSE 0 END) AS SuccessCount,
    SUM(CASE WHEN Success = 0 THEN 1 ELSE 0 END) AS FailureCount
FROM AuditLogs
GROUP BY Action
ORDER BY Count DESC;
```

**? Verify:**
- All major actions tracked
- Reasonable success/failure ratios

---

## 4. ERROR LOGGING VERIFICATION

### Check All Error Logs
```sql
SELECT TOP 20
    e.Id,
    e.UserId,
    u.Email,
    e.ExceptionType,
    e.ExceptionMessage,
    e.RequestPath,
    e.RequestMethod,
    e.StatusCode,
    e.IpAddress,
    e.Timestamp,
    DATEDIFF(MINUTE, e.Timestamp, GETUTCDATE()) AS MinutesAgo
FROM ErrorLogs e
LEFT JOIN AspNetUsers u ON e.UserId = u.Id
ORDER BY e.Timestamp DESC;
```

**? Verify:**
- Only expected errors logged (test exceptions)
- StackTrace column populated (not shown here for brevity)
- StatusCode = 500 for server errors, 429 for rate limit

### Check Errors by Type
```sql
SELECT 
    ExceptionType,
    COUNT(*) AS ErrorCount,
    MAX(Timestamp) AS LastOccurrence
FROM ErrorLogs
GROUP BY ExceptionType
ORDER BY ErrorCount DESC;
```

**? Verify:**
- No unexpected error types
- Test exceptions only

### Check Rate Limit Violations (429 Errors)
```sql
SELECT 
    RequestPath,
    IpAddress,
    COUNT(*) AS ViolationCount,
    MAX(Timestamp) AS LastViolation
FROM ErrorLogs
WHERE StatusCode = 429
GROUP BY RequestPath, IpAddress
ORDER BY ViolationCount DESC;
```

**? Verify:**
- Rate limit violations logged correctly
- RequestPath shows endpoint hit (e.g., /Identity/Account/Login)

---

## 5. PASSWORD MANAGEMENT VERIFICATION

### Check Password Ages
```sql
SELECT 
    Email,
    LastPasswordChangeDate,
    PasswordExpiryDate,
    MustChangePassword,
    DATEDIFF(DAY, LastPasswordChangeDate, GETUTCDATE()) AS DaysSinceChange,
    DATEDIFF(DAY, GETUTCDATE(), PasswordExpiryDate) AS DaysUntilExpiry,
    CASE 
        WHEN PasswordExpiryDate < GETUTCDATE() THEN 'EXPIRED'
        WHEN DATEDIFF(DAY, GETUTCDATE(), PasswordExpiryDate) <= 14 THEN 'EXPIRING SOON'
        ELSE 'OK'
    END AS Status
FROM AspNetUsers
WHERE LastPasswordChangeDate IS NOT NULL
ORDER BY PasswordExpiryDate;
```

**? Verify:**
- LastPasswordChangeDate set for all users
- PasswordExpiryDate = LastPasswordChangeDate + 90 days
- Status shows correct password age state

### Check Password History
```sql
SELECT 
    u.Email,
    ph.CreatedDate,
    LEN(ph.HashedPassword) AS HashLength,
    ROW_NUMBER() OVER (PARTITION BY u.Email ORDER BY ph.CreatedDate DESC) AS PasswordNumber
FROM PasswordHistories ph
INNER JOIN AspNetUsers u ON ph.UserId = u.Id
ORDER BY u.Email, ph.CreatedDate DESC;
```

**? Verify:**
- Last 2 passwords stored for each user
- HashedPassword length > 100
- PasswordNumber 1 = current password

### Check Users with Expiring Passwords (Next 14 Days)
```sql
SELECT 
    Email,
    LastPasswordChangeDate,
    PasswordExpiryDate,
    DATEDIFF(DAY, GETUTCDATE(), PasswordExpiryDate) AS DaysUntilExpiry
FROM AspNetUsers
WHERE PasswordExpiryDate IS NOT NULL
  AND PasswordExpiryDate > GETUTCDATE()
  AND DATEDIFF(DAY, GETUTCDATE(), PasswordExpiryDate) <= 14
ORDER BY PasswordExpiryDate;
```

**? Verify:**
- Users with passwords expiring soon identified
- Can send notification emails (future enhancement)

### Check Users with Expired Passwords
```sql
SELECT 
    Email,
    PasswordExpiryDate,
    DATEDIFF(DAY, PasswordExpiryDate, GETUTCDATE()) AS DaysExpired,
    MustChangePassword
FROM AspNetUsers
WHERE PasswordExpiryDate < GETUTCDATE()
ORDER BY PasswordExpiryDate;
```

**? Verify:**
- Expired passwords identified
- MustChangePassword flag can be set manually if needed

---

## 6. FILE UPLOAD VERIFICATION

### Check Users with Uploaded Files
```sql
SELECT 
    Email,
    ResumePath,
    PhotoPath,
    CASE WHEN ResumePath IS NOT NULL THEN 'Yes' ELSE 'No' END AS HasResume,
    CASE WHEN PhotoPath IS NOT NULL THEN 'Yes' ELSE 'No' END AS HasPhoto
FROM AspNetUsers
ORDER BY Email;
```

**? Verify:**
- ResumePath: /uploads/resumes/{guid}.pdf or .docx
- PhotoPath: /uploads/photos/{guid}.jpg or .png
- All registered users have resume (required)

### Manual File System Check
```powershell
# Run this in PowerShell to check uploaded files

# Check resumes folder
Get-ChildItem "C:\Users\Isaac\Desktop\AceJobAgencyApp\AceJobAgencyApp\wwwroot\uploads\resumes" | 
    Select-Object Name, Length, LastWriteTime

# Check photos folder
Get-ChildItem "C:\Users\Isaac\Desktop\AceJobAgencyApp\AceJobAgencyApp\wwwroot\uploads\photos" | 
    Select-Object Name, Length, LastWriteTime
```

**? Verify:**
- Filenames are GUIDs (not original filenames)
- File extensions are allowed types (.pdf, .docx, .jpg, .png)
- File sizes are reasonable

---

## 7. COMPREHENSIVE STATISTICS

### Overall Application Statistics
```sql
SELECT 
    'Total Users' AS Metric, 
    COUNT(*) AS Value 
FROM AspNetUsers

UNION ALL

SELECT 
    'Active Sessions', 
    COUNT(*) 
FROM UserSessions 
WHERE IsActive = 1

UNION ALL

SELECT 
    'Total Audit Logs', 
    COUNT(*) 
FROM AuditLogs

UNION ALL

SELECT 
    'Total Error Logs', 
    COUNT(*) 
FROM ErrorLogs

UNION ALL

SELECT 
    'Successful Logins (Last 24h)', 
    COUNT(*) 
FROM AuditLogs 
WHERE Action = 'Login-Success' 
  AND Timestamp >= DATEADD(HOUR, -24, GETUTCDATE())

UNION ALL

SELECT 
    'Failed Logins (Last 24h)', 
    COUNT(*) 
FROM AuditLogs 
WHERE Action = 'Login-Failed' 
  AND Timestamp >= DATEADD(HOUR, -24, GETUTCDATE())

UNION ALL

SELECT 
    'Passwords Changed (Last 30 days)', 
    COUNT(*) 
FROM AuditLogs 
WHERE Action = 'PasswordChange-Success' 
  AND Timestamp >= DATEADD(DAY, -30, GETUTCDATE())

UNION ALL

SELECT 
    'Rate Limit Violations (Last 24h)', 
    COUNT(*) 
FROM ErrorLogs 
WHERE StatusCode = 429 
  AND Timestamp >= DATEADD(HOUR, -24, GETUTCDATE());
```

**? Review:**
- All metrics should show reasonable values
- No abnormal spikes in failed logins or errors

---

## 8. SECURITY VERIFICATION

### Check for Plaintext NRICs (SHOULD BE 0!)
```sql
SELECT 
    Email,
    EncryptedNRIC,
    CASE 
        WHEN EncryptedNRIC LIKE 'S%' OR EncryptedNRIC LIKE 'T%' 
        THEN 'PLAINTEXT - SECURITY ISSUE!' 
        ELSE 'Encrypted OK' 
    END AS EncryptionStatus
FROM AspNetUsers
WHERE EncryptedNRIC IS NOT NULL;
```

**? CRITICAL:**
- **All should show "Encrypted OK"**
- **If any show "PLAINTEXT", encryption is broken!**

### Check for Plaintext Passwords (SHOULD BE 0!)
```sql
SELECT 
    Email,
    PasswordHash,
    CASE 
        WHEN LEN(PasswordHash) < 50 
        THEN 'PLAINTEXT - CRITICAL SECURITY ISSUE!' 
        ELSE 'Hashed OK' 
    END AS HashStatus
FROM AspNetUsers;
```

**? CRITICAL:**
- **All should show "Hashed OK"**
- **If any show "PLAINTEXT", password hashing is broken!**

### Check Anti-Forgery Token Usage
```sql
-- Check audit logs for CSRF attempts (if logging implemented)
SELECT 
    Action,
    Details,
    Timestamp
FROM AuditLogs
WHERE Details LIKE '%CSRF%' OR Details LIKE '%token%'
ORDER BY Timestamp DESC;
```

**? Verify:**
- No CSRF-related security events
- All forms protected by anti-forgery tokens

---

## 9. CLEANUP QUERIES (OPTIONAL)

### Delete Test Users (CAUTION!)
```sql
-- View test users first
SELECT Id, Email FROM AspNetUsers WHERE Email LIKE '%test%';

-- Delete test user and all related data (REPLACE with actual email)
DECLARE @UserId NVARCHAR(450) = (SELECT Id FROM AspNetUsers WHERE Email = 'test@test.com');

DELETE FROM UserSessions WHERE UserId = @UserId;
DELETE FROM AuditLogs WHERE UserId = @UserId;
DELETE FROM PasswordHistories WHERE UserId = @UserId;
DELETE FROM ErrorLogs WHERE UserId = @UserId;
DELETE FROM AspNetUsers WHERE Id = @UserId;
```

### Clear Old Audit Logs (Older than 90 days)
```sql
-- View count first
SELECT COUNT(*) AS LogsToDelete
FROM AuditLogs
WHERE Timestamp < DATEADD(DAY, -90, GETUTCDATE());

-- Delete if satisfied with count
DELETE FROM AuditLogs
WHERE Timestamp < DATEADD(DAY, -90, GETUTCDATE());
```

### Clear Old Error Logs (Older than 30 days)
```sql
-- View count first
SELECT COUNT(*) AS ErrorsToDelete
FROM ErrorLogs
WHERE Timestamp < DATEADD(DAY, -30, GETUTCDATE());

-- Delete if satisfied with count
DELETE FROM ErrorLogs
WHERE Timestamp < DATEADD(DAY, -30, GETUTCDATE());
```

---

## 10. PERFORMANCE QUERIES

### Check Database Size
```sql
SELECT 
    name AS DatabaseName,
    size * 8 / 1024 AS SizeMB
FROM sys.master_files
WHERE database_id = DB_ID()
ORDER BY name;
```

### Check Table Sizes
```sql
SELECT 
    t.NAME AS TableName,
    p.rows AS RowCounts,
    SUM(a.total_pages) * 8 / 1024 AS TotalSpaceMB
FROM sys.tables t
INNER JOIN sys.indexes i ON t.OBJECT_ID = i.object_id
INNER JOIN sys.partitions p ON i.object_id = p.OBJECT_ID AND i.index_id = p.index_id
INNER JOIN sys.allocation_units a ON p.partition_id = a.container_id
WHERE t.is_ms_shipped = 0
GROUP BY t.Name, p.Rows
ORDER BY TotalSpaceMB DESC;
```

### Check Index Usage
```sql
SELECT 
    OBJECT_NAME(i.object_id) AS TableName,
    i.name AS IndexName,
    i.type_desc AS IndexType,
    s.user_seeks,
    s.user_scans,
    s.user_lookups,
    s.user_updates
FROM sys.indexes i
LEFT JOIN sys.dm_db_index_usage_stats s 
    ON i.object_id = s.object_id AND i.index_id = s.index_id
WHERE OBJECTPROPERTY(i.object_id, 'IsUserTable') = 1
ORDER BY TableName, IndexName;
```

---

## ? VERIFICATION COMPLETE CHECKLIST

After running all queries, verify:

- [ ] All users have encrypted NRIC (Base64 format)
- [ ] All passwords are hashed (PBKDF2 format)
- [ ] Active sessions exist for logged-in users
- [ ] All actions are audited (Registration, Login, Logout, PasswordChange)
- [ ] Errors are logged to ErrorLogs table
- [ ] Password ages are tracked correctly
- [ ] Password history stored (last 2 passwords)
- [ ] File paths are correct (/uploads/resumes/, /uploads/photos/)
- [ ] No plaintext sensitive data in database
- [ ] Statistics show reasonable values

---

## ?? If All Checks Pass:

**Your application is:**
- ? **Secure** - All data properly encrypted/hashed
- ? **Audited** - Complete activity trail
- ? **Functional** - All features working
- ? **Production-Ready** - Database schema correct

---

**Ready for deployment! ??**
