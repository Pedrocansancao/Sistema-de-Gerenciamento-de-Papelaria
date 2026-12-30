using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace PapelariaDb
{
    public static class EmailService
    {
        public static async Task EnviarAsync(
            string para, string assunto, string corpo)
        {
            var remetente = Environment.GetEnvironmentVariable(
                "PAPELARIA_EMAIL");

            var senhaApp = Environment.GetEnvironmentVariable(
                "PAPELARIA_EMAIL_APP_PASSWORD");

            if (string.IsNullOrWhiteSpace(remetente) ||
                string.IsNullOrWhiteSpace(senhaApp))
            {
                throw new InvalidOperationException(
                    "Configure as variáveis de ambiente de e-mail.");
            }

            using var msg = new MailMessage(
                remetente, para, assunto, corpo);

            using var smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(remetente, senhaApp)
            };

            await smtp.SendMailAsync(msg);
        }
    }
}