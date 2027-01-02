    using Microsoft.AspNetCore.Identity;
    namespace CouponBook.Data.Entities;

    public class User : IdentityUser<int>
    {

        // Id , PhoneNumber , Email is Inherited from IdentityUser<int>
        public string FullName { get; set; } = "";
        public string Language { get; set; } = "ar";
        public bool IsCustomer { get; set; } = true; //
        public bool IsAdmin { get; set; } // ???
        public UserStatus Status { get; set; } = UserStatus.Active;
        public decimal TotalSavings { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow; //
        public DateTime? DeletedAt { get; set; }
        public List<ProviderUser> ProviderAccounts { get; set; } = new();
    }
