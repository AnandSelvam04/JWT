namespace SuperMarketPOS.Core.DTOs.User
{
    public class UpdateUserRequest
    {
        public int UserId { get; set; }
        public string? Username { get; set; }
        public int? RoleId { get; set; }
        public bool? IsActive { get; set; }
    }
}
