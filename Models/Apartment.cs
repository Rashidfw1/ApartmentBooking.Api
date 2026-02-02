namespace ApartmentBooking.Api.Models
{
    public class Apartment
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int RoomsCount { get; set; }
        public int BathroomsCount { get; set; }
        public decimal PricePerNight { get; set; }
        public string Location { get; set; }
        public bool IsActive { get; set; }

        public ICollection<Booking> Bookings { get; set; }
    }

}
