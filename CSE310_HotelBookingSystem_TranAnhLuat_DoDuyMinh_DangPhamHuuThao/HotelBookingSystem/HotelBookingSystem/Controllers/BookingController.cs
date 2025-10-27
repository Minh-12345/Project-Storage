using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HotelBookingSystem.Data;
using HotelBookingSystem.Models;

namespace HotelBookingSystem.Controllers
{
    [Authorize] // Bắt buộc đăng nhập
    public class BookingController : Controller
    {
        private readonly HotelDbContext _context;

        private string? CurrentUser => User?.Identity?.Name;
        private bool IsAdmin => User.IsInRole("Admin");

        // Trạng thái đặt phòng
        private const int STATUS_PENDING = 1;
        private const int STATUS_CONFIRMED = 2;
        private const int STATUS_CANCELLED = 3;
        private const int STATUS_COMPLETED = 4;

        private readonly IWebHostEnvironment _env;

        public BookingController(HotelDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // 📌 Trang danh sách booking
        public async Task<IActionResult> Index()
        {
            IQueryable<Booking> query = _context.Bookings
                .Include(b => b.BookingStatus)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.UsernameNavigation);

            if (!IsAdmin && !string.IsNullOrEmpty(CurrentUser))
            {
                query = query.Where(b => b.Username == CurrentUser);
            }

            var list = await query.OrderByDescending(b => b.CheckIn).ToListAsync();
            return View(list);
        }

        // Khi Admin gọi Details
        public async Task<IActionResult> Details(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.BookingStatus)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.UsernameNavigation)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();
            if (IsAdmin)
            {
                ViewBag.Source = "Admin";
            }
            else
            {
                if (booking.Username != CurrentUser) return Forbid();
                ViewBag.Source = "Customer";
            }
            return View(booking);
        }

        // Khi Customer từ Checkout
        public IActionResult DetailsForCustomer(int id)
        {
            var booking = _context.Bookings
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.BookingStatus)
                .FirstOrDefault(b => b.BookingId == id);

            if (booking == null) return NotFound();

            ViewBag.Source = "Customer"; // flag khác
            return View("Details", booking); // dùng cùng 1 view Details.cshtml
        }

        // 📌 Xác nhận booking (Đặt ngay hoặc Thanh toán)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(int bookingId, string paymentMethod, string actionType)
        {
            var booking = await _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null) return NotFound();
            if (!IsAdmin && booking.Username != CurrentUser) return Forbid();

            booking.PaymentMethod = paymentMethod;

            if (actionType == "Book")
            {
                booking.BookingStatusId = STATUS_PENDING;
                TempData["Success"] = "Đặt phòng thành công (Pending).";
            }
            else if (actionType == "Pay")
            {
                booking.BookingStatusId = STATUS_COMPLETED;
                booking.Payments.Add(new Payment
                {
                    BookingId = booking.BookingId,
                    Amount = booking.TotalPrice ?? 0m,
                    PaymentMethod = paymentMethod
                });
                if (booking.Room != null) booking.Room.IsAvailable = true;
                TempData["Success"] = "Thanh toán thành công (Completed).";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", new { id = booking.BookingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStatus(int id, int statusId)
        {
            var booking = _context.Bookings.Find(id);
            if (booking == null) return NotFound();

            booking.BookingStatusId = statusId;
            _context.SaveChanges();

            TempData["Success"] = "Booking status updated successfully.";

            return RedirectToAction("Details", new { id = booking.BookingId });

        }

        // GET: Booking/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Room).ThenInclude(r => r.RoomImages)
                .Include(b => b.BookingStatus)
                .Include(b => b.UsernameNavigation)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // POST: Booking/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Booking model, List<IFormFile> RoomImages)
        {
            if (id != model.BookingId) return NotFound();

            if (ModelState.IsValid)
            {
                var dbBooking = await _context.Bookings
                    .Include(b => b.Room).ThenInclude(r => r.RoomImages)
                    .Include(b => b.BookingStatus)
                    .Include(b => b.UsernameNavigation)
                    .FirstOrDefaultAsync(b => b.BookingId == id);

                if (dbBooking == null) return NotFound();

                // 🔹 Update các field được phép
                dbBooking.CheckIn = model.CheckIn;
                dbBooking.CheckOut = model.CheckOut;
                dbBooking.NumAdults = model.NumAdults;
                dbBooking.NumChildren = model.NumChildren;
                dbBooking.StayDurationHours = model.StayDurationHours;
                dbBooking.TotalPrice = model.TotalPrice;
                dbBooking.PaymentMethod = model.PaymentMethod;

                // 🔹 Upload ảnh mới (nếu có)
                if (RoomImages != null && RoomImages.Any() && dbBooking.Room != null)
                {
                    var uploadsFolder = Path.Combine(_env.WebRootPath, "images/rooms");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    foreach (var file in RoomImages)
                    {
                        if (file.Length > 0)
                        {
                            var fileName = Path.GetFileName(file.FileName);
                            var filePath = Path.Combine(uploadsFolder, fileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            dbBooking.Room.RoomImages.Add(new RoomImage
                            {
                                RoomId = dbBooking.RoomId,
                                ImageUrl = fileName
                            });
                        }
                    }
                }

                await _context.SaveChangesAsync();
                return RedirectToAction("Details", new { id = dbBooking.BookingId });
            }

            // 🔹 Nếu lỗi ModelState, fetch lại booking để hiển thị lại
            var bookingWithNav = await _context.Bookings
                .Include(b => b.Room).ThenInclude(r => r.RoomImages)
                .Include(b => b.BookingStatus)
                .Include(b => b.UsernameNavigation)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            return View(bookingWithNav);
        }


        // GET: Booking/Delete/5
        public IActionResult Delete(int id)
        {
            var booking = _context.Bookings
                .Include(b => b.Room)
                .FirstOrDefault(b => b.BookingId == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound();

            // Xóa các Payment liên quan
            _context.Payments.RemoveRange(booking.Payments);

            // Xóa Booking
            _context.Bookings.Remove(booking);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // 📌 Cancel booking action
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Room)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound();

            // Chỉ customer có thể cancel booking của mình
            if (!IsAdmin && booking.Username != CurrentUser)
                return Forbid();

            // Chỉ có thể cancel booking đang Pending và chưa checkin
            if (booking.BookingStatusId != STATUS_PENDING)
            {
                TempData["Error"] = "Only pending bookings can be cancelled.";
                return RedirectToAction("Details", new { id = booking.BookingId });
            }

            var today = DateOnly.FromDateTime(DateTime.Today);
            if (booking.CheckIn.HasValue && booking.CheckIn.Value <= today)
            {
                TempData["Error"] = "Cannot cancel booking on or after check-in date.";
                return RedirectToAction("Details", new { id = booking.BookingId });
            }

            // Cập nhật trạng thái thành Cancelled
            booking.BookingStatusId = STATUS_CANCELLED;

            // Giải phóng phòng nếu cần
            if (booking.Room != null)
            {
                booking.Room.IsAvailable = true;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Booking has been cancelled successfully.";
            return RedirectToAction("Details", new { id = booking.BookingId });
        }

    }
}
