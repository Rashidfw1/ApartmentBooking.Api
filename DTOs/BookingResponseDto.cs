namespace ApartmentBooking.Api.DTOs
{
    public class BookingResponseDto
    {
        public int Id { get; set; }
        public int ApartmentId { get; set; }
        public string ApartmentName { get; set; }
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string UserEmail { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public int NumberOfGuests { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; }
        public string Notes { get; set; }
        public string RejectionReason { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}