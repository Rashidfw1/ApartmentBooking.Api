using System.ComponentModel.DataAnnotations;

namespace ApartmentBooking.Api.DTOs
{
    public class ApartmentCreateDto
    {
        [Required(ErrorMessage = "اسم الشقة مطلوب")]
        [MaxLength(200)]
        public string Name { get; set; }

        [Range(1, 10, ErrorMessage = "عدد الغرف يجب أن يكون بين 1 و 10")]
        public int RoomsCount { get; set; }

        [Range(1, 5, ErrorMessage = "عدد الحمامات يجب أن يكون بين 1 و 5")]
        public int BathroomsCount { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "السعر يجب أن يكون أكبر من 0")]
        public decimal PricePerNight { get; set; }

        [Required(ErrorMessage = "الموقع مطلوب")]
        [MaxLength(300)]
        public string Location { get; set; }

        public bool IsActive { get; set; } = true;
    }
}