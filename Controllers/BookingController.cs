using ApartmentBooking.Api.Data;
using ApartmentBooking.Api.DTOs;
using ApartmentBooking.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApartmentBooking.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BookingController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BookingController(AppDbContext context)
        {
            _context = context;
        }

        // ✅ Helper method للحصول على UserId بطريقة صحيحة
        private string GetCurrentUserId()
        {
            // جرب كل الطرق الممكنة للحصول على UserId
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")
                      ?? User.FindFirstValue("nameid")
                      ?? User.FindFirstValue("sub")
                      ?? User.FindFirst("id")?.Value;

            return userId;
        }

        /// <summary>
        /// إنشاء حجز جديد
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] BookingCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // ✅ الحصول على UserId
            var userId = GetCurrentUserId();

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new
                {
                    message = "لم يتم العثور على معرف المستخدم في التوكن",
                    availableClaims = User.Claims.Select(c => new { c.Type, c.Value }).ToList()
                });
            }

            // ✅ التحقق من وجود المستخدم في قاعدة البيانات
            var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
            if (!userExists)
            {
                return BadRequest(new
                {
                    message = "المستخدم غير موجود في قاعدة البيانات. يرجى تسجيل الدخول مرة أخرى",
                    userId = userId
                });
            }

            // التحقق من صحة التواريخ
            if (dto.CheckInDate < DateTime.Today)
                return BadRequest(new { message = "تاريخ تسجيل الدخول لا يمكن أن يكون في الماضي" });

            if (dto.CheckOutDate <= dto.CheckInDate)
                return BadRequest(new { message = "تاريخ المغادرة يجب أن يكون بعد تاريخ الدخول" });

            // التحقق من وجود الشقة وأنها نشطة
            var apartment = await _context.Apartments.FindAsync(dto.ApartmentId);
            if (apartment == null)
                return NotFound(new { message = "الشقة غير موجودة" });

            if (!apartment.IsActive)
                return BadRequest(new { message = "الشقة غير متاحة للحجز حالياً" });

            // التحقق من تضارب التواريخ
            var hasConflict = await _context.Bookings.AnyAsync(b =>
                b.ApartmentId == dto.ApartmentId &&
                b.Status != BookingStatus.Cancelled &&
                b.Status != BookingStatus.Rejected &&
                (
                    (dto.CheckInDate >= b.CheckInDate && dto.CheckInDate < b.CheckOutDate) ||
                    (dto.CheckOutDate > b.CheckInDate && dto.CheckOutDate <= b.CheckOutDate) ||
                    (dto.CheckInDate <= b.CheckInDate && dto.CheckOutDate >= b.CheckOutDate)
                )
            );

            if (hasConflict)
                return BadRequest(new { message = "الشقة محجوزة بالفعل في هذه التواريخ" });

            // حساب عدد الليالي والسعر الإجمالي
            var numberOfNights = (dto.CheckOutDate - dto.CheckInDate).Days;
            var totalPrice = numberOfNights * apartment.PricePerNight;

            var booking = new Booking
            {
                UserId = userId,
                ApartmentId = dto.ApartmentId,
                CheckInDate = dto.CheckInDate,
                CheckOutDate = dto.CheckOutDate,
                NumberOfGuests = dto.NumberOfGuests,
                TotalPrice = totalPrice,
                Status = BookingStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                Notes = dto.Notes
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // إعادة تحميل البيانات مع العلاقات
            await _context.Entry(booking)
                .Reference(b => b.Apartment)
                .LoadAsync();
            await _context.Entry(booking)
                .Reference(b => b.User)
                .LoadAsync();

            var response = MapToResponseDto(booking);

            return CreatedAtAction(nameof(GetById), new { id = booking.Id }, response);
        }

        /// <summary>
        /// الحصول على حجز معين حسب الـ ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var userId = GetCurrentUserId();
            var isAdmin = User.IsInRole("Admin");

            var booking = await _context.Bookings
                .Include(b => b.Apartment)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return NotFound(new { message = "الحجز غير موجود" });

            // السماح للمستخدم برؤية حجوزاته فقط، والأدمن يرى كل شيء
            if (!isAdmin && booking.UserId != userId)
                return Forbid();

            var response = MapToResponseDto(booking);
            return Ok(response);
        }

        /// <summary>
        /// الحصول على جميع حجوزات المستخدم الحالي
        /// </summary>
        [HttpGet("my")]
        public async Task<IActionResult> GetMyBookings([FromQuery] string status = null)
        {
            var userId = GetCurrentUserId();

            var query = _context.Bookings
                .Include(b => b.Apartment)
                .Where(b => b.UserId == userId);

            // فلترة حسب الحالة إذا تم تحديدها
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(b => b.Status == status);
            }

            var bookings = await query
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var response = bookings.Select(MapToResponseDto).ToList();
            return Ok(response);
        }

        /// <summary>
        /// الحصول على جميع الحجوزات (للأدمن فقط)
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll([FromQuery] string status = null, [FromQuery] int? apartmentId = null)
        {
            var query = _context.Bookings
                .Include(b => b.Apartment)
                .Include(b => b.User)
                .AsQueryable();

            // فلترة حسب الحالة
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(b => b.Status == status);
            }

            // فلترة حسب الشقة
            if (apartmentId.HasValue)
            {
                query = query.Where(b => b.ApartmentId == apartmentId.Value);
            }

            var bookings = await query
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var response = bookings.Select(MapToResponseDto).ToList();
            return Ok(response);
        }

        /// <summary>
        /// الموافقة على الحجز (للأدمن فقط)
        /// </summary>
        [HttpPut("{id}/approve")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Apartment)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return NotFound(new { message = "الحجز غير موجود" });

            if (booking.Status == BookingStatus.Cancelled)
                return BadRequest(new { message = "لا يمكن الموافقة على حجز ملغي" });

            if (booking.Status == BookingStatus.Approved)
                return BadRequest(new { message = "الحجز معتمد بالفعل" });

            // التحقق من عدم وجود تضارب قبل الموافقة
            var hasConflict = await _context.Bookings.AnyAsync(b =>
                b.Id != id &&
                b.ApartmentId == booking.ApartmentId &&
                b.Status == BookingStatus.Approved &&
                (
                    (booking.CheckInDate >= b.CheckInDate && booking.CheckInDate < b.CheckOutDate) ||
                    (booking.CheckOutDate > b.CheckInDate && booking.CheckOutDate <= b.CheckOutDate) ||
                    (booking.CheckInDate <= b.CheckInDate && booking.CheckOutDate >= b.CheckOutDate)
                )
            );

            if (hasConflict)
                return BadRequest(new { message = "يوجد حجز معتمد متضارب مع هذه التواريخ" });

            booking.Status = BookingStatus.Approved;
            await _context.SaveChangesAsync();

            var response = MapToResponseDto(booking);
            return Ok(response);
        }

        /// <summary>
        /// رفض الحجز (للأدمن فقط)
        /// </summary>
        [HttpPut("{id}/reject")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reject(int id, [FromBody] RejectBookingDto dto)
        {
            var booking = await _context.Bookings
                .Include(b => b.Apartment)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return NotFound(new { message = "الحجز غير موجود" });

            if (booking.Status == BookingStatus.Cancelled)
                return BadRequest(new { message = "لا يمكن رفض حجز ملغي" });

            if (booking.Status == BookingStatus.Rejected)
                return BadRequest(new { message = "الحجز مرفوض بالفعل" });

            booking.Status = BookingStatus.Rejected;
            booking.RejectionReason = dto?.Reason;
            await _context.SaveChangesAsync();

            var response = MapToResponseDto(booking);
            return Ok(response);
        }

        /// <summary>
        /// إلغاء الحجز من قبل المستخدم
        /// </summary>
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = GetCurrentUserId();

            var booking = await _context.Bookings
                .Include(b => b.Apartment)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return NotFound(new { message = "الحجز غير موجود" });

            if (booking.UserId != userId)
                return Forbid();

            if (booking.Status == BookingStatus.Cancelled)
                return BadRequest(new { message = "الحجز ملغي بالفعل" });

            // منع الإلغاء إذا كان تاريخ الدخول قريب جداً (مثلاً خلال 24 ساعة)
            var hoursDifference = (booking.CheckInDate - DateTime.UtcNow).TotalHours;
            if (hoursDifference < 24 && hoursDifference > 0)
                return BadRequest(new { message = "لا يمكن إلغاء الحجز قبل أقل من 24 ساعة من موعد الدخول" });

            booking.Status = BookingStatus.Cancelled;
            await _context.SaveChangesAsync();

            var response = MapToResponseDto(booking);
            return Ok(response);
        }

        /// <summary>
        /// حذف الحجز نهائياً (للأدمن فقط)
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);

            if (booking == null)
                return NotFound(new { message = "الحجز غير موجود" });

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        /// <summary>
        /// التحقق من توفر الشقة في فترة معينة
        /// </summary>
        [HttpGet("check-availability")]
        [AllowAnonymous]
        public async Task<IActionResult> CheckAvailability(
            [FromQuery] int apartmentId,
            [FromQuery] DateTime checkIn,
            [FromQuery] DateTime checkOut)
        {
            if (checkOut <= checkIn)
                return BadRequest(new { message = "تاريخ المغادرة يجب أن يكون بعد تاريخ الدخول" });

            var apartment = await _context.Apartments.FindAsync(apartmentId);
            if (apartment == null)
                return NotFound(new { message = "الشقة غير موجودة" });

            var hasConflict = await _context.Bookings.AnyAsync(b =>
                b.ApartmentId == apartmentId &&
                (b.Status == BookingStatus.Approved || b.Status == BookingStatus.Pending) &&
                (
                    (checkIn >= b.CheckInDate && checkIn < b.CheckOutDate) ||
                    (checkOut > b.CheckInDate && checkOut <= b.CheckOutDate) ||
                    (checkIn <= b.CheckInDate && checkOut >= b.CheckOutDate)
                )
            );

            var numberOfNights = (checkOut - checkIn).Days;
            var totalPrice = numberOfNights * apartment.PricePerNight;

            return Ok(new
            {
                isAvailable = !hasConflict && apartment.IsActive,
                apartmentId = apartmentId,
                checkInDate = checkIn,
                checkOutDate = checkOut,
                numberOfNights = numberOfNights,
                pricePerNight = apartment.PricePerNight,
                totalPrice = totalPrice
            });
        }

        /// <summary>
        /// للتجربة فقط: عرض Claims الموجودة في الـ Token
        /// </summary>
        [HttpGet("debug/claims")]
        public IActionResult GetClaims()
        {
            var claims = User.Claims.Select(c => new
            {
                Type = c.Type,
                Value = c.Value
            }).ToList();

            var userId = GetCurrentUserId();

            return Ok(new
            {
                extractedUserId = userId,
                allClaims = claims
            });
        }

        // Helper method لتحويل Booking إلى DTO
        private BookingResponseDto MapToResponseDto(Booking booking)
        {
            return new BookingResponseDto
            {
                Id = booking.Id,
                ApartmentId = booking.ApartmentId,
                ApartmentName = booking.Apartment?.Name,
                UserId = booking.UserId,
                UserName = booking.User?.FullName,
                UserEmail = booking.User?.Email,
                CheckInDate = booking.CheckInDate,
                CheckOutDate = booking.CheckOutDate,
                NumberOfGuests = booking.NumberOfGuests,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                Notes = booking.Notes,
                RejectionReason = booking.RejectionReason,
                CreatedAt = booking.CreatedAt
            };
        }
    }
}