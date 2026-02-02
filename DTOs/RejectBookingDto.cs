using System.ComponentModel.DataAnnotations;

namespace ApartmentBooking.Api.DTOs
{
    public class RejectBookingDto
    {
        [MaxLength(500, ErrorMessage = "سبب الرفض لا يمكن أن يتجاوز 500 حرف")]
        public string Reason { get; set; }
    }
}