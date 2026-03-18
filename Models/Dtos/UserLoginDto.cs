using System.ComponentModel.DataAnnotations;

namespace ApiEcommerce.Models.Dtos
{
    public class UserLoginDto
    {

        [Required(ErrorMessage = "El campo username es requerido")]
        public string? Username { get; set; }

        [Required(ErrorMessage = "El campo name es requerido")]
        public string? Password { get; set; }

    }
}
