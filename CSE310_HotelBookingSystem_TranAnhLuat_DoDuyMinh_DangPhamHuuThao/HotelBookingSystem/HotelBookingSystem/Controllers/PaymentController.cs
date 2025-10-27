using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using HotelBookingSystem.Data;
using HotelBookingSystem.Models;

namespace HotelBookingSystem.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly HotelDbContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private const int STATUS_CANCELLED = 3;
        private const int STATUS_COMPLETED = 4;

        public PaymentController(HotelDbContext db, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _httpContextAccessor = httpContextAccessor;
        }

        // GET: Payment/Create
        public async Task<IActionResult> Create(int bookingId)
        {
            var booking = await _db.Bookings
                .Include(b => b.Payments)
                .Include(b => b.Room)
                .ThenInclude(r => r!.RoomType)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
                return NotFound();

            if (booking.BookingStatusId == STATUS_CANCELLED || booking.BookingStatusId == STATUS_COMPLETED)
            {
                TempData["Error"] = "Không thể thanh toán cho booking đã hủy hoặc đã hoàn tất.";
                return RedirectToAction("Details", "Booking", new { id = bookingId });
            }

            var alreadyPaid = booking.Payments.Sum(p => p.Amount ?? 0m);
            var total = booking.TotalPrice ?? 0m;
            var due = total - alreadyPaid;

            if (due <= 0)
            {
                TempData["Info"] = "Booking đã thanh toán đủ.";
                return RedirectToAction("Details", "Booking", new { id = bookingId });
            }

            ViewBag.Booking = booking;
            ViewBag.AlreadyPaid = alreadyPaid;
            ViewBag.Total = total;
            ViewBag.Due = due;

            return View();
        }

        // POST: Payment/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int bookingId, decimal amount)
        {
            if (amount <= 0)
            {
                TempData["Error"] = "Số tiền không hợp lệ.";
                return RedirectToAction("Details", "Booking", new { id = bookingId });
            }

            var booking = await _db.Bookings
                .Include(b => b.Payments)
                .Include(b => b.Room)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
                return NotFound();

            if (booking.BookingStatusId == STATUS_CANCELLED || booking.BookingStatusId == STATUS_COMPLETED)
            {
                TempData["Error"] = "Không thể thanh toán cho booking đã hủy hoặc đã hoàn tất.";
                return RedirectToAction("Details", "Booking", new { id = bookingId });
            }

            var alreadyPaid = booking.Payments.Sum(p => p.Amount ?? 0m);
            var total = booking.TotalPrice ?? 0m;
            var due = total - alreadyPaid;

            if (due <= 0)
            {
                TempData["Info"] = "Booking đã thanh toán đủ.";
                return RedirectToAction("Details", "Booking", new { id = bookingId });
            }

            if (amount > due) amount = due;

            // Lấy thông tin receptionist hiện tại nếu có
            var currentUsername = _httpContextAccessor.HttpContext?.User?.Identity?.Name;
            var receptionistId = await _db.Receptionists
                .Where(r => r.Username == currentUsername)
                .Select(r => r.ReceptionistId)
                .FirstOrDefaultAsync();

            _db.Payments.Add(new Payment
            {
                BookingId = bookingId,
                Amount = amount,
                PaymentMethod = "Manual",
                ReceptionistId = receptionistId > 0 ? receptionistId : null
            });

            await _db.SaveChangesAsync();

            // Nếu đã đủ tiền => chuyển Completed & trả phòng
            alreadyPaid += amount;
            if (alreadyPaid >= total && total > 0)
            {
                booking.BookingStatusId = STATUS_COMPLETED;
                if (booking.Room != null) booking.Room.IsAvailable = true;
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = "Thanh toán thành công.";
            return RedirectToAction("Details", "Booking", new { id = bookingId });
        }

        // ============ ADMIN FUNCTIONS ============
        
        // GET: Payment/Index - Admin và Receptionist xem tất cả payments
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Index()
        {
            var payments = await _db.Payments
                .Include(p => p.Booking)
                .ThenInclude(b => b.Room)
                .ThenInclude(r => r.RoomType)
                .Include(p => p.Booking.UsernameNavigation)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return View(payments);
        }

        // GET: Payment/Details/5 - Admin và Receptionist xem chi tiết payment
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var payment = await _db.Payments
                .Include(p => p.Booking)
                .ThenInclude(b => b.Room)
                .ThenInclude(r => r.RoomType)
                .Include(p => p.Booking.UsernameNavigation)
                .FirstOrDefaultAsync(p => p.PaymentId == id);

            if (payment == null) return NotFound();

            return View(payment);
        }

        // GET: Payment/Reports - Admin xem báo cáo doanh thu
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reports(DateTime? startDate, DateTime? endDate)
        {
            // Mặc định là tháng hiện tại
            if (!startDate.HasValue)
                startDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            
            if (!endDate.HasValue)
                endDate = startDate.Value.AddMonths(1).AddDays(-1);

            var payments = await _db.Payments
                .Include(p => p.Booking)
                .ThenInclude(b => b.Room)
                .ThenInclude(r => r.RoomType)
                .Where(p => p.PaymentDate >= startDate && p.PaymentDate <= endDate)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            // Tính toán thống kê
            var totalRevenue = payments.Sum(p => p.Amount ?? 0);
            var totalTransactions = payments.Count;
            var dailyRevenue = payments
                .GroupBy(p => p.PaymentDate?.Date)
                .Select(g => new { Date = g.Key, Revenue = g.Sum(p => p.Amount ?? 0) })
                .OrderBy(x => x.Date)
                .ToList();
            
            var roomTypeRevenue = payments
                .GroupBy(p => p.Booking?.Room?.RoomType?.RoomTypeName ?? "Unknown")
                .Select(g => new { RoomType = g.Key, Revenue = g.Sum(p => p.Amount ?? 0) })
                .OrderByDescending(x => x.Revenue)
                .ToList();

            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalTransactions = totalTransactions;
            ViewBag.DailyRevenue = dailyRevenue;
            ViewBag.RoomTypeRevenue = roomTypeRevenue;

            return View(payments);
        }

        // POST: Payment/Delete/5 - Admin xóa payment (nếu cần thiết)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string reason)
        {
            var payment = await _db.Payments
                .Include(p => p.Booking)
                .FirstOrDefaultAsync(p => p.PaymentId == id);

            if (payment == null) return NotFound();

            // Cập nhật lại booking status nếu cần
            if (payment.Booking != null)
            {
                var remainingPayments = await _db.Payments
                    .Where(p => p.BookingId == payment.BookingId && p.PaymentId != id)
                    .SumAsync(p => p.Amount ?? 0);

                var totalPrice = payment.Booking.TotalPrice ?? 0;
                
                if (remainingPayments < totalPrice && payment.Booking.BookingStatusId == STATUS_COMPLETED)
                {
                    // Nếu xóa payment làm thiếu tiền thì chuyển về Confirmed
                    payment.Booking.BookingStatusId = 2; // STATUS_CONFIRMED
                    if (payment.Booking.Room != null)
                        payment.Booking.Room.IsAvailable = false; // Phòng không available nếu chưa thanh toán đủ
                }
            }

            _db.Payments.Remove(payment);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Đã xóa payment. Lý do: {reason}";
            return RedirectToAction(nameof(Index));
        }
    }
}
