using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace PapelariaDb
{
    public static class EmailService
    {
        // >>> PREENCHA ESTES DOIS CAMPOS <<<
        // Gmail: ative a verificação em duas etapas e crie uma "Senha de app" em
        // https://myaccount.google.com/apppasswords  (não use a senha normal da conta).
        private const string Remetente = "seu-email@gmail.com";
	private const string SenhaApp = "SUA_SENHA_DE_APLICATIVO";

        public static async Task EnviarAsync(string para, string assunto, string corpo)
        {
            using var msg = new MailMessage(Remetente, para, assunto, corpo);
            using var smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(Remetente, SenhaApp)
            };
            await smtp.SendMailAsync(msg);
        }
    }
}
