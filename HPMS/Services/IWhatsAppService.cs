namespace HPMS.Services
{
    // Services/WhatsAppService.cs
    public interface IWhatsAppService
    {
        Task<bool> SendMessageAsync(string phoneNumber, string message);
        Task<bool> SendReportAsync(string phoneNumber, string reportUrl, string ownerName);
    }

    public class WhatsAppService : IWhatsAppService
    {
        private readonly IConfiguration _configuration;

        public WhatsAppService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<bool> SendMessageAsync(string phoneNumber, string message)
        {
            try
            {
                // Using Twilio WhatsApp API (you'll need to install Twilio package)
                var accountSid = _configuration["Twilio:AccountSid"];
                var authToken = _configuration["Twilio:AuthToken"];
                var fromNumber = _configuration["Twilio:WhatsAppFrom"];
                
                // Implementation for Twilio or your preferred WhatsApp provider
                // This is a simplified version - you'll need to implement based on your provider
                
                var formattedNumber = phoneNumber.StartsWith("+") ? phoneNumber : $"+{phoneNumber}";
                
                // Placeholder for actual WhatsApp implementation
                Console.WriteLine($"WhatsApp to {formattedNumber}: {message}");
                
                return true;
            }
            catch (Exception ex)
            {
                // Log error
                return false;
            }
        }

        public async Task<bool> SendReportAsync(string phoneNumber, string reportUrl, string ownerName)
        {
            var message = $"Hello {ownerName}, your monthly property report is ready. Download it here: {reportUrl}";
            return await SendMessageAsync(phoneNumber, message);
        }
    }
}