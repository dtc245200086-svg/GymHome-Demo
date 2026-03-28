using System;
using System.ComponentModel.DataAnnotations;

namespace GymHome_Demo.Models
{
    public class Member
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Họ và tên")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Điện thoại")]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Cấp bậc")]
        public string Tier { get; set; } = "Standard"; // e.g. Standard, Premium, VIP

        [Required]
        [Display(Name = "Thời hạn gói")]
        public string MembershipDuration { get; set; } = "Month"; // Day, Week, Month, Year

        [Display(Name = "Gói đang dùng")]
        public string PackageName { get; set; } = string.Empty;

        [Display(Name = "Số buổi còn lại")]
        public int SessionsRemaining { get; set; } = 0; // for session-based packages

        [DataType(DataType.Date)]
        [Display(Name = "Ngày tham gia")]
        public DateTime JoinDate { get; set; } = DateTime.UtcNow;

        // Computed expiry based on duration and tier (demo logic)
        public DateTime ExpireDate
        {
            get
            {
                // Preserve earlier demo behavior by giving Premium/VIP extended durations
                if (Tier == "Premium") return JoinDate.AddMonths(6);
                if (Tier == "VIP") return JoinDate.AddYears(1);

                return MembershipDuration switch
                {
                    "Day" => JoinDate.AddDays(1),
                    "Week" => JoinDate.AddDays(7),
                    "Year" => JoinDate.AddYears(1),
                    _ => JoinDate.AddMonths(1),
                };
            }
        }

        public int DaysLeft => (int)Math.Max((ExpireDate - DateTime.UtcNow).TotalDays, 0);

        // Link to application user account (optional)
        public string AccountUsername { get; set; } = string.Empty;
        [Display(Name = "Ảnh đại diện")]
        public string AvatarUrl { get; set; } = string.Empty;
    }
}
