using HotelBookingSystem.Data;
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Controllers
{
    [Authorize]
    public class CustomerInfoController : Controller
    {
        private readonly HotelDbContext _context;

        public CustomerInfoController(HotelDbContext context)
        {
            _context = context;
        }

        // GET: CustomerInfo/Details/username
        public async Task<IActionResult> Details(string username)
        {
            if (username == null)
                return NotFound();

            var customer = await _context.CustomerInfos
                                         .FirstOrDefaultAsync(c => c.Username == username);
            if (customer == null)
                return NotFound();

            return View(customer);
        }

        // GET: CustomerInfo/Edit/username
        public async Task<IActionResult> Edit(string username)
        {
            if (username == null)
                return NotFound();

            var customer = await _context.CustomerInfos
                                         .FirstOrDefaultAsync(c => c.Username == username);
            if (customer == null)
                return NotFound();

            return View(customer);
        }

        // POST: CustomerInfo/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("CustomerInfoId,FullName,Email,Username,Phone,Address,DateOfBirth,Gender")] CustomerInfo customerInfo)
        {
            if (id != customerInfo.CustomerInfoId)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(customerInfo);
                    await _context.SaveChangesAsync();
                    return RedirectToAction("Details", new { username = customerInfo.Username });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.CustomerInfos.Any(c => c.CustomerInfoId == customerInfo.CustomerInfoId))
                        return NotFound();
                    else
                        throw;
                }
            }
            return View(customerInfo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string username, string password)
        {
            if (ModelState.IsValid)
            {
                var account = new Account
                {
                    Username = username,
                    Password = password 
                };

                _context.Accounts.Add(account);
                await _context.SaveChangesAsync();

                return RedirectToAction("Create", "CustomerInfo", new { username = account.Username });
            }

            return View();
        }

        [HttpGet]
        public IActionResult Create(string username)
        {
            var model = new CustomerInfo
            {
                Username = username
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CustomerInfo customerInfo)
        {
            if (ModelState.IsValid)
            {
                _context.Add(customerInfo);
                await _context.SaveChangesAsync();

                TempData["ProfileMessage"] = "Profile completed successfully!";

                return RedirectToAction("Index", "Home");
            }
            return View(customerInfo);
        }

    }
}
