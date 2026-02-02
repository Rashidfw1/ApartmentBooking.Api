using Microsoft.AspNetCore.Identity;

namespace ApartmentBooking.Api.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; }
    }
}
