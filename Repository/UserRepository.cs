using ApiEcommerce.Data;
using ApiEcommerce.Models;
using ApiEcommerce.Models.Dtos;
using ApiEcommerce.Repository.IRepository;
using Mapster;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace ApiEcommerce.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly ApplicationDbContext _db;
        private string? secretKey;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserRepository(ApplicationDbContext db, IConfiguration configuration, 
            UserManager<ApplicationUser> userManager ,RoleManager<IdentityRole> roleManager)
        {
            _db = db;
            secretKey = configuration.GetValue<string>("ApiSettings:SecretKey");
            _userManager = userManager;
            _roleManager = roleManager;
        }


        public ApplicationUser? GetUser(string id)
        {
            return _db.ApplicationUsers.FirstOrDefault(u => u.Id == id);
        }

        public ICollection<ApplicationUser> GetUsers()
        {
            return _db.ApplicationUsers.OrderBy(u => u.UserName).ToList();
        }

        public bool IsUniqueUser(string username)
        {
            var lowerUsername = username.ToLower().Trim();

            return !_db.Users.Any(u => u.Username.ToLower().Trim() == lowerUsername);

        }

        public async Task<UserLoginResponseDto> Login(UserLoginDto userLoginDto)
        {
            if (string.IsNullOrEmpty(userLoginDto.Username)) 
            { 
                return manageBadTokenResponse("Username es requerido");

            }

            var userNameLower = userLoginDto.Username.ToLower().Trim();

            var user = await _db.ApplicationUsers.FirstOrDefaultAsync<ApplicationUser>(u => u.UserName != null && u.UserName.ToLower().Trim() == userNameLower);

            if (user == null) 
            {
                return manageBadTokenResponse("Username no encontrado");
            }

            if (userLoginDto.Password == null) {


                return manageBadTokenResponse("Password requerido");
            
            }

            bool isValid = await _userManager.CheckPasswordAsync(user, userLoginDto.Password);


            if (!isValid)
            {
                return manageBadTokenResponse("Credenciales incorrectas");
            }

            return await manageTokenCreation(user);


        }

        public async Task<UserLoginResponseDto> manageTokenCreation(ApplicationUser user)
        {
            //JWT
            var handlerToken = new JwtSecurityTokenHandler();

            if (string.IsNullOrWhiteSpace(secretKey))
            {
                throw new InvalidOperationException("SecretKey no esta configurado");
            }

            var roles = await _userManager.GetRolesAsync(user);

            var key = Encoding.UTF8.GetBytes(secretKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim("id", user.Id.ToString()),
                    new Claim("username", user.UserName ?? string.Empty),
                    new Claim(ClaimTypes.Role, roles.FirstOrDefault() ?? string.Empty)
                }),
                Expires = DateTime.UtcNow.AddHours(2),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = handlerToken.CreateToken(tokenDescriptor);

            return new UserLoginResponseDto()
            {
                Token = handlerToken.WriteToken(token),
                User = user.Adapt<UserDataDto>(),
                Message = "Usuario loggeado correctamente"
            };
        }

        public UserLoginResponseDto manageBadTokenResponse(string message)
        {
            return new UserLoginResponseDto()
            {
                Token = "",
                User = null,
                Message = $"{message}"
            };
        }

        public async Task<UserDataDto> Register(CreateUserDto createUserDto)
        {
            if (string.IsNullOrEmpty(createUserDto.Username))
            {
                throw new ArgumentNullException("El username es requerido");
            }

            if (createUserDto.Password == null)
            {
                throw new ArgumentNullException("El password es requerido");
            }

            var user = new ApplicationUser()
            {
                UserName = createUserDto.Username,
                Email = createUserDto.Username,
                NormalizedEmail = createUserDto.Username.ToUpper(),
                Name = createUserDto.Name,
            };

            var result = await _userManager.CreateAsync(user, createUserDto.Password);
            if (result.Succeeded)
            {

                var userRole = createUserDto.Role ?? "User";
                var roleExists = await _roleManager.RoleExistsAsync(userRole);
                if (!roleExists)
                {
                    var identityRole = new IdentityRole(userRole);
                    await _roleManager.CreateAsync(identityRole);
                }
                await _userManager.AddToRoleAsync(user, userRole);
                var createdUser = _db.ApplicationUsers.FirstOrDefault(u => u.UserName == createUserDto.Username);
                return createdUser.Adapt<UserDataDto>();
            }
            var errors = string.Join(",", result.Errors.Select(e => e.Description));
            throw new ApplicationException($"No se pudo realizar el registro: {errors}");
        }

    }
}
