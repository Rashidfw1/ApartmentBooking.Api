using ApartmentBooking.Api.Data;
using ApartmentBooking.Api.DTOs;
using ApartmentBooking.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApartmentBooking.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ApartmentController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ApartmentController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var apartments = await _context.Apartments.ToListAsync();
            return Ok(apartments);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var apartment = await _context.Apartments.FindAsync(id);
            if (apartment == null)
                return NotFound(new { message = "الشقة غير موجودة" });

            return Ok(apartment);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ApartmentCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var apartment = new Apartment
            {
                Name = dto.Name,
                RoomsCount = dto.RoomsCount,
                BathroomsCount = dto.BathroomsCount,
                PricePerNight = dto.PricePerNight,
                Location = dto.Location,
                IsActive = dto.IsActive
            };

            _context.Apartments.Add(apartment);
            await _context.SaveChangesAsync();

            var result = new ApartmentResponseDto
            {
                Id = apartment.Id,
                Name = apartment.Name,
                RoomsCount = apartment.RoomsCount,
                BathroomsCount = apartment.BathroomsCount,
                PricePerNight = apartment.PricePerNight,
                Location = apartment.Location,
                IsActive = apartment.IsActive
            };

            return CreatedAtAction(nameof(GetById), new { id = apartment.Id }, result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ApartmentCreateDto updated)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var apartment = await _context.Apartments.FindAsync(id);
            if (apartment == null)
                return NotFound(new { message = "الشقة غير موجودة" });

            apartment.Name = updated.Name;
            apartment.RoomsCount = updated.RoomsCount;
            apartment.BathroomsCount = updated.BathroomsCount;
            apartment.PricePerNight = updated.PricePerNight;
            apartment.Location = updated.Location;
            apartment.IsActive = updated.IsActive;

            await _context.SaveChangesAsync();

            return Ok(apartment);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var apartment = await _context.Apartments.FindAsync(id);
            if (apartment == null)
                return NotFound(new { message = "الشقة غير موجودة" });

            _context.Apartments.Remove(apartment);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}