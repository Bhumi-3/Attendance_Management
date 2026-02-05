using System.ComponentModel.DataAnnotations;

namespace WebApplication10.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Please select your role")]
        public string SelectedRole { get; set; }  // Admin OR Manager OR Employee

        [Required(ErrorMessage = "Please enter your email")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Please enter your password")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
    }
}