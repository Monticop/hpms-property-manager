using Microsoft.AspNetCore.Identity.UI.Services;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

public class EmailSender : IEmailSender
{
    private readonly IConfiguration _config;

    public EmailSender(IConfiguration config)
    {
        _config = config;
    }

    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var host = _config["Smtp:Host"] ?? throw new ArgumentNullException("Smtp:Host");
        var portString = _config["Smtp:Port"] ?? throw new ArgumentNullException("Smtp:Port");
        var username = _config["Smtp:Username"] ?? throw new ArgumentNullException("Smtp:Username");
        var password = _config["Smtp:Password"] ?? throw new ArgumentNullException("Smtp:Password");

        var smtpClient = new SmtpClient(host)
        {
            Port = int.Parse(portString),
            Credentials = new NetworkCredential(username, password),
            EnableSsl = true,
        };

        var mail = new MailMessage
        {
            From = new MailAddress(username, "Habineza Property Management"),
            Subject = subject,
            Body = htmlMessage,
            IsBodyHtml = true
        };

        mail.To.Add(email);

        await smtpClient.SendMailAsync(mail);
    }
}
