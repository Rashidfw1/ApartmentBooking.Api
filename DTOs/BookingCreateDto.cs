using System.ComponentModel.DataAnnotations;

namespace ApartmentBooking.Api.DTOs
{
    public class BookingCreateDto
    {
        [Required(ErrorMessage = "معرف الشقة مطلوب")]
        public int ApartmentId { get; set; }

        [Required(ErrorMessage = "تاريخ تسجيل الدخول مطلوب")]
        public DateTime CheckInDate { get; set; }

        [Required(ErrorMessage = "تاريخ المغادرة مطلوب")]
        public DateTime CheckOutDate { get; set; }

        [Range(1, 20, ErrorMessage = "عدد الضيوف يجب أن يكون بين 1 و 20")]
        public int NumberOfGuests { get; set; } = 1;

        [MaxLength(500, ErrorMessage = "الملاحظات لا يمكن أن تتجاوز 500 حرف")]
        public string Notes { get; set; }
    }
}