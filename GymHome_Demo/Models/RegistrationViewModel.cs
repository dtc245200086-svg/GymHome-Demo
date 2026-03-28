using System.ComponentModel.DataAnnotations;

namespace GymHome_Demo.Models
{
    public class RegistrationViewModel
    {
        public int? MemberId { get; set; }

        [Required]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Điện thoại")]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Cấp bậc")]
        public string Tier { get; set; } = "Standard"; // Standard, Premium, VIP

        [Required]
        [Display(Name = "Thời hạn gói")]
        public string MembershipDuration { get; set; } = "Month"; // Day, Week, Month, Year

        [Required]
        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Xác nhận mật khẩu")]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
