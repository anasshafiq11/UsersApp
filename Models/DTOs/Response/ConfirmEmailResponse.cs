namespace Users.API.Models.DTOs.Response
{
    public class ConfirmEmailResponse
    {
        public string Email { get; set; } = string.Empty;
        public string PasswordToken { get; set; } = string.Empty;
    }

}
