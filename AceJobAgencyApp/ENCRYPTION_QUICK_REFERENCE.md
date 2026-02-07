# Quick Reference: Using Encryption Service

## ?? Quick Start Guide

### 1. Inject the Service
```csharp
public class MyPageModel : PageModel
{
    private readonly IEncryptionService _encryptionService;

    public MyPageModel(IEncryptionService encryptionService)
    {
        _encryptionService = encryptionService;
    }
}
```

### 2. Encrypt Before Saving
```csharp
// Registration
user.EncryptedNRIC = _encryptionService.EncryptNric(Input.NRIC);
await _context.SaveChangesAsync();
```

### 3. Decrypt When Displaying
```csharp
// Display
var decryptedNric = _encryptionService.DecryptNric(user.EncryptedNRIC);
var maskedNric = decryptedNric.MaskNric(1, 4); // S****567A
```

---

## ?? Common Scenarios

### Scenario 1: User Registration
```csharp
public async Task<IActionResult> OnPostAsync()
{
    var user = new ApplicationUser
    {
        // ... other fields ...
        EncryptedNRIC = _encryptionService.EncryptNric(Input.NRIC)
    };
    
    await _userManager.CreateAsync(user, Input.Password);
}
```

### Scenario 2: Display User Profile
```csharp
public async Task OnGetAsync()
{
    var user = await _userManager.GetUserAsync(User);
    DecryptedNric = _encryptionService.DecryptNric(user.EncryptedNRIC);
    MaskedNric = DecryptedNric.MaskNric();
}
```

### Scenario 3: Update User Information
```csharp
public async Task<IActionResult> OnPostUpdateAsync()
{
    var user = await _userManager.GetUserAsync(User);
    user.EncryptedNRIC = _encryptionService.EncryptNric(Input.NewNRIC);
    await _userManager.UpdateAsync(user);
}
```

### Scenario 4: Search by NRIC
```csharp
public async Task<ApplicationUser> FindByNricAsync(string nric)
{
    var encryptedSearch = _encryptionService.EncryptNric(nric);
    return await _context.Users
        .FirstOrDefaultAsync(u => u.EncryptedNRIC == encryptedSearch);
}
```

---

## ?? Display Patterns

### Pattern 1: Always Masked
```razor
<dd>@Model.DecryptedNric.MaskNric()</dd>
```

### Pattern 2: Show/Hide Toggle
```razor
<dd>
    <span id="nric">@Model.MaskedNric</span>
    <button onclick="toggleNric()">Show</button>
</dd>

<script>
function toggleNric() {
    var elem = document.getElementById('nric');
    elem.textContent = elem.textContent.includes('*') 
        ? '@Model.DecryptedNric' 
        : '@Model.MaskedNric';
}
</script>
```

### Pattern 3: Admin View (Full Display)
```razor
@if (User.IsInRole("Admin"))
{
    <dd>@Model.DecryptedNric</dd>
}
else
{
    <dd>@Model.MaskedNric</dd>
}
```

---

## ?? Important Don'ts

### ? DON'T: Store plaintext NRIC
```csharp
user.EncryptedNRIC = Input.NRIC; // WRONG!
```

### ? DON'T: Display encrypted value directly
```razor
<dd>@user.EncryptedNRIC</dd> <!-- WRONG! Shows gibberish -->
```

### ? DON'T: Decrypt without authentication
```csharp
// WRONG! Check if user is authenticated first
var nric = _encryptionService.DecryptNric(user.EncryptedNRIC);
```

### ? DO: Always check authentication
```csharp
if (User.Identity.IsAuthenticated)
{
    var nric = _encryptionService.DecryptNric(user.EncryptedNRIC);
}
```

---

## ?? Troubleshooting

### Issue: "Encryption key must be configured"
**Solution:** Add to `appsettings.json`:
```json
"Encryption": {
  "Key": "your-base64-key-here",
  "IV": "your-base64-iv-here"
}
```

### Issue: "Error decrypting data"
**Possible Causes:**
1. Wrong encryption key
2. Corrupted data
3. Data not encrypted with same key

**Solution:**
```csharp
try
{
    var decrypted = _encryptionService.DecryptNric(encrypted);
}
catch (CryptographicException ex)
{
    // Log error, show user-friendly message
    DecryptedNric = "Unable to decrypt";
}
```

### Issue: Empty/null values
**Solution:**
```csharp
if (!string.IsNullOrEmpty(user.EncryptedNRIC))
{
    DecryptedNric = _encryptionService.DecryptNric(user.EncryptedNRIC);
}
else
{
    DecryptedNric = "Not provided";
}
```

---

## ?? Testing Checklist

- [ ] Encrypt a value
- [ ] Save to database
- [ ] Verify encrypted in SQL Server Object Explorer
- [ ] Retrieve from database
- [ ] Decrypt successfully
- [ ] Original value matches decrypted value
- [ ] Masked display works
- [ ] Show/Hide toggle works
- [ ] Logout prevents access to data

---

## ?? Support

For issues or questions:
1. Check `PHASE4_ENCRYPTION_COMPLETE.md`
2. Review `PHASE4_SUMMARY.md`
3. Run `Tests/EncryptionTest.cs`
4. Consult ASP.NET Core documentation
