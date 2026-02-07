using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace AceJobAgencyApp.Models
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(100)]
        [PersonalData]
        public string? FirstName { get; set; }

        [StringLength(100)]
        [PersonalData]
        public string? LastName { get; set; }

        [StringLength(50)]
        [PersonalData]
        public string? Gender { get; set; }

        [PersonalData]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(500)]
        [PersonalData]
        public string? EncryptedNRIC { get; set; }

        [StringLength(500)]
        public string? ResumePath { get; set; }

        [StringLength(500)]
        public string? PhotoPath { get; set; }

        [StringLength(1000)]
        [PersonalData]
        public string? WhoAmI { get; set; }

        // Password age tracking
        public DateTime? LastPasswordChangeDate { get; set; }
        public DateTime? PasswordExpiryDate { get; set; }
        public bool MustChangePassword { get; set; }
    }
}