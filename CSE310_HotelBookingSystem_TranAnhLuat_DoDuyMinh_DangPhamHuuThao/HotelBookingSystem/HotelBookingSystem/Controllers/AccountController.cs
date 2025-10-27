using BCrypt.Net;
using HotelBookingSystem.Data;     // DbContext
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Crypto.Generators;   // Account entity
using System.Security.Claims;

namespace HotelBookingSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly HotelDbContext _db;
        private const string Scheme = "app-cookie";

        public AccountController(HotelDbContext db) => _db = db;

        // ===== Register =====
        [HttpGet, AllowAnonymous]
        public IActionResult Register() => View();        

        public async Task<IActionResult> AccountType()
        {
            var accountTypes = await _db.AccountTypes
                                    .Include(a => a.Accounts)
                                    .ToListAsync();
            return View(accountTypes);
        }

        public IActionResult CreateAccountType()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAccountType(AccountType accountType)
        {
            if (ModelState.IsValid)
            {
                _db.Add(accountType);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(AccountType));
            }
            return View(accountType);
        }

        public async Task<IActionResult> EditAccountType(int? id)
        {
            if (id == null) return NotFound();

            var accountType = await _db.AccountTypes.FindAsync(id);
            if (accountType == null) return NotFound();

            return View(accountType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAccountType(int id, AccountType accountType)
        {
            if (id != accountType.AccountTypeId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _db.Update(accountType);
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_db.AccountTypes.Any(e => e.AccountTypeId == id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(AccountType));
            }
            return View(accountType);
        }

        public async Task<IActionResult> DeleteAccountType(int? id)
        {
            if (id == null) return NotFound();

            var accountType = await _db.AccountTypes
                                    .FirstOrDefaultAsync(m => m.AccountTypeId == id);
            if (accountType == null) return NotFound();

            return View(accountType);
        }

        [HttpPost, ActionName("DeleteAccountType")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AccountDeleteConfirmed(int id)
        {
            var accountType = await _db.AccountTypes.FindAsync(id);
            if (accountType != null)
            {
                _db.AccountTypes.Remove(accountType);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(AccountType));
        }

        [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
        public async Task<IActionResult> Register(string username, string password)
        {
            username = (username ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(string.Empty, "Vui lòng nhập đầy đủ Username và Password.");
                return View();
            }

            // Kiểm tra trùng username
            if (await _db.Accounts.FindAsync(username) != null)
            {
                ModelState.AddModelError(nameof(username), "Username đã tồn tại.");
                return View();
            }

            var hash = BCrypt.Net.BCrypt.HashPassword(password);

            _db.Accounts.Add(new Account
            {
                Username = username,
                Password = hash,
                AccountTypeId = 2, // Customer
                IsActive = true
            });

            await _db.SaveChangesAsync();

            // Redirect sang Customer/Create để điền profile
            return RedirectToAction("Create", "Customer", new { username = username });
        }

        // ===== Login =====
        [HttpGet, AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            username = (username ?? string.Empty).Trim();

            var acc = await _db.Accounts.FirstOrDefaultAsync(x => x.Username == username);

            if (acc == null)
            {
                ModelState.AddModelError(string.Empty, "Sai thông tin đăng nhập.");
                ViewData["ReturnUrl"] = returnUrl;
                return View();
            }

            if (!acc.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản đã bị vô hiệu hoá.");
                ViewData["ReturnUrl"] = returnUrl;
                return View();
            }

            if (!BCrypt.Net.BCrypt.Verify(password, acc.Password))
            {
                ModelState.AddModelError(string.Empty, "Sai thông tin đăng nhập.");
                ViewData["ReturnUrl"] = returnUrl;
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, acc.Username),
                new Claim(ClaimTypes.Role, acc.AccountTypeId == 1 ? "Admin" : "Customer")
            };

            var identity = new ClaimsIdentity(claims, Scheme);

            // Nếu sau này  thêm checkbox RememberMe thì bind bool rememberMe và set IsPersistent = rememberMe
            var authProps = new AuthenticationProperties
            {
                IsPersistent = true // ghi nhớ phiên đăng nhập theo ExpireTimeSpan cấu hình cookie
            };

            await HttpContext.SignInAsync(Scheme, new ClaimsPrincipal(identity), authProps);

            // Ưu tiên returnUrl nếu hợp lệ (LocalUrl) -> tránh open redirect
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        // ===== Logout (POST chuẩn) =====
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(Scheme);
            return RedirectToAction(nameof(Login));
        }

        // ===== (Tuỳ chọn) Cho phép gõ GET /Account/Logout khi test =====
        [HttpGet, ActionName("Logout"), AllowAnonymous]
        public async Task<IActionResult> LogoutGet()
        {
            await HttpContext.SignOutAsync(Scheme);
            return RedirectToAction(nameof(Login));
        }

        // ===== Access Denied =====
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            // Bạn có thể trả về View riêng nếu đã tạo Views/Account/AccessDenied.cshtml
            // return View();
            Response.StatusCode = 403;
            return Content("Access Denied");
        }

        // ===== Backward compatible cho Program cũ (nếu từng dùng /Account/Denied) =====
        [AllowAnonymous]
        public IActionResult Denied()
        {
            Response.StatusCode = 403;
            return Content("Access Denied");
        }

        #region ===== Account CRUD (Admin) =====

        //[Authorize(Roles = "Admin")]
        public async Task<IActionResult> Account()
        {
            var accounts = await _db.Accounts.Include(a => a.AccountType).ToListAsync();
            return View(accounts);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult CreateAccount()
        {
            ViewBag.AccountTypes = new SelectList(_db.AccountTypes, "AccountTypeId", "AccountTypeName");
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateAccount(Account account, string password)
        {
            if (ModelState.IsValid)
            {
                if (await _db.Accounts.AnyAsync(a => a.Username == account.Username))
                {
                    ModelState.AddModelError(nameof(account.Username), "Username đã tồn tại.");
                    return View(account);
                }

                account.Password = BCrypt.Net.BCrypt.HashPassword(password);
                account.CreatedAt = DateTime.Now;
                account.IsActive = true;

                _db.Accounts.Add(account);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(account);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EditAccount(string username)
        {
            if (username == null) return NotFound();

            var account = await _db.Accounts.FindAsync(username);
            if (account == null) return NotFound();

            ViewBag.AccountTypes = new SelectList(_db.AccountTypes, "AccountTypeId", "AccountTypeName", account.AccountTypeId);

            var model = new AccountEditViewModel
            {
                Username = account.Username,
                AccountTypeId = account.AccountTypeId,
                IsActive = account.IsActive
            };

            return View(model);
        }


        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EditAccount(string username, AccountEditViewModel model)
        {
            if (username != model.Username) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.AccountTypes = new SelectList(_db.AccountTypes, "AccountTypeId", "AccountTypeName", model.AccountTypeId);
                return View(model);
            }

            var account = await _db.Accounts.FindAsync(username);
            if (account == null) return NotFound();

            account.AccountTypeId = model.AccountTypeId;
            account.IsActive = model.IsActive;

            if (!string.IsNullOrEmpty(model.NewPassword))
            {
                account.Password = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
            }

            _db.Update(account);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Account));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteAccount(string username)
        {
            if (string.IsNullOrEmpty(username))
                return NotFound();

            var account = await _db.Accounts
                .Include(a => a.AccountType)
                .FirstOrDefaultAsync(a => a.Username == username);

            if (account == null)
                return NotFound();

            return View(account);
        }


        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteAccountConfirmed(string username)
        {
            if (string.IsNullOrEmpty(username))
                return NotFound();

            // Load account cùng các dữ liệu liên quan
            var account = await _db.Accounts
                .Include(a => a.Bookings)
                .Include(a => a.CustomerInfos)
                .Include(a => a.Rooms)
                .FirstOrDefaultAsync(a => a.Username == username);

            if (account == null)
                return NotFound();

            // Xóa các bản ghi liên quan theo thứ tự
            if (account.Bookings.Any())
                _db.Bookings.RemoveRange(account.Bookings);

            if (account.CustomerInfos.Any())
                _db.CustomerInfos.RemoveRange(account.CustomerInfos);

            if (account.Rooms.Any())
                _db.Rooms.RemoveRange(account.Rooms);

            // Xóa account
            _db.Accounts.Remove(account);

            try
            {
                await _db.SaveChangesAsync();
                TempData["Msg"] = $"Đã xóa tài khoản {username} và dữ liệu liên quan.";
            }
            catch (DbUpdateException ex)
            {
                TempData["Error"] = $"Không thể xóa tài khoản {username} do ràng buộc dữ liệu: {ex.Message}";
            }

            return RedirectToAction(nameof(Account));
        }


        #endregion

    }
}
