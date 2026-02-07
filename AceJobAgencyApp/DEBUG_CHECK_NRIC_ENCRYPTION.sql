-- Check what's actually stored in the database

SELECT TOP 5
    Email,
    EncryptedNRIC,
    LEN(EncryptedNRIC) AS Length,
    CASE 
        WHEN EncryptedNRIC LIKE 'S%' OR EncryptedNRIC LIKE 'T%' THEN '? PLAINTEXT (NOT ENCRYPTED!)'
        WHEN LEN(EncryptedNRIC) < 20 THEN '? TOO SHORT (NOT ENCRYPTED!)'
        ELSE '? Likely Encrypted'
    END AS Status
FROM AspNetUsers
WHERE EncryptedNRIC IS NOT NULL;

-- Example of what you SHOULD see:
-- EncryptedNRIC: "AQAAAAEAACcQAAAAEHn+..." (Base-64, length > 50)

-- Example of what's WRONG:
-- EncryptedNRIC: "S1234567A" (Plaintext, length = 9)
