using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class Booking
{
    [Key]
    public int BookingId { get; set; }

    public int? RoomId { get; set; }

    [StringLength(50)]
    public string? Username { get; set; }

    public DateOnly? CheckIn { get; set; }

    public DateOnly? CheckOut { get; set; }

    public int? NumAdults { get; set; }

    public int? NumChildren { get; set; }

    public int? StayDurationHours { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? TotalPrice { get; set; }

    public int? BookingStatusId { get; set; }

    [StringLength(50)]
    public string? PaymentMethod { get; set; }

    [ForeignKey("BookingStatusId")]
    [InverseProperty("Bookings")]
    public virtual BookingStatus? BookingStatus { get; set; }

    [InverseProperty("Booking")]
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [ForeignKey("RoomId")]
    [InverseProperty("Bookings")]
    public virtual Room? Room { get; set; }

    [ForeignKey("Username")]
    [InverseProperty("Bookings")]
    public virtual Account? UsernameNavigation { get; set; }
}
