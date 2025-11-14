using System.Net;
using System.Net.Mail;
using BlazorCTH.Server.Modelo;
using Microsoft.Extensions.Configuration;

namespace BlazorCTH.Server.Services
{
    public interface IEmailService
    {
        Task EnviarCorreoBienvenida(string email, string nombreUsuario);
        Task EnviarConfirmacionPrestamo(string email, string nombreUsuario, string nombreLibro, DateTime fechaDevolucion);
        Task EnviarRecordatorioDevolucion(string email, string nombreUsuario, string nombreLibro, DateTime fechaDevolucion, int diasRestantes);
        Task EnviarNotificacionAtraso(string email, string nombreUsuario, string nombreLibro, int diasAtraso, decimal multa);
        Task EnviarNotificacionReservaDisponible(string email, string nombreUsuario, string nombreLibro, DateTime fechaExpiracion);
        Task EnviarNotificacionPrestamo(string email, string nombreUsuario, Prestamo prestamo, Libro? libro);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly string _smtpUsername;
        private readonly string _smtpPassword;
        private readonly string _fromEmail;
        private readonly string _fromName;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
            _smtpHost = _configuration["EmailSettings:SmtpHost"];
            _smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"]);
            _smtpUsername = _configuration["EmailSettings:SmtpUsername"];
            _smtpPassword = _configuration["EmailSettings:SmtpPassword"];
            _fromEmail = _configuration["EmailSettings:FromEmail"];
            _fromName = _configuration["EmailSettings:FromName"];
        }

        private async Task EnviarEmail(string destinatario, string asunto, string cuerpoHtml)
        {
            try
            {
                using var client = new SmtpClient(_smtpHost, _smtpPort)
                {
                    EnableSsl = true,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(_smtpUsername, _smtpPassword)
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(_fromEmail, _fromName),
                    Subject = asunto,
                    Body = cuerpoHtml,
                    IsBodyHtml = true
                };

                mailMessage.To.Add(destinatario);

                await client.SendMailAsync(mailMessage);
            }
            catch (Exception ex)
            {
                // Log del error
                Console.WriteLine($"Error al enviar email: {ex.Message}");
                throw;
            }
        }

        public async Task EnviarCorreoBienvenida(string email, string nombreUsuario)
        {
            var asunto = "¡Bienvenido a Biblioteca CTH!";
            var cuerpo = $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #1976D2 0%, #64B5F6 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .button {{ display: inline-block; padding: 12px 30px; background: #1976D2; color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
                        .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 12px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>📚 Biblioteca CTH</h1>
                        </div>
                        <div class='content'>
                            <h2>¡Hola, {nombreUsuario}!</h2>
                            <p>Te damos la más cordial bienvenida a la <strong>Biblioteca CTH</strong>.</p>
                            <p>Tu cuenta ha sido creada exitosamente. Ahora puedes:</p>
                            <ul>
                                <li>✅ Explorar nuestro catálogo de libros</li>
                                <li>✅ Agregar libros a favoritos</li>
                                <li>✅ Realizar préstamos</li>
                                <li>✅ Hacer reservas</li>
                            </ul>
                            <p>Estamos aquí para ayudarte a descubrir tu próxima gran lectura.</p>
                            <div style='text-align: center;'>
                                <a href='https://tudominio.com/libros' class='button'>Explorar Catálogo</a>
                            </div>
                        </div>
                        <div class='footer'>
                            <p>© 2025 Biblioteca CTH. Todos los derechos reservados.</p>
                            <p>Este es un correo automático, por favor no responder.</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmail(email, asunto, cuerpo);
        }

        public async Task EnviarConfirmacionPrestamo(string email, string nombreUsuario, string nombreLibro, DateTime fechaDevolucion)
        {
            var asunto = "Confirmación de Préstamo - Biblioteca CTH";
            var cuerpo = $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #4CAF50 0%, #81C784 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .info-box {{ background: white; padding: 20px; border-left: 4px solid #4CAF50; margin: 20px 0; border-radius: 5px; }}
                        .highlight {{ color: #1976D2; font-weight: bold; font-size: 18px; }}
                        .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 12px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>✅ Préstamo Confirmado</h1>
                        </div>
                        <div class='content'>
                            <h2>Hola, {nombreUsuario}</h2>
                            <p>Tu préstamo ha sido registrado exitosamente:</p>
                            <div class='info-box'>
                                <p><strong>📖 Libro:</strong> {nombreLibro}</p>
                                <p><strong>📅 Fecha de Devolución:</strong> <span class='highlight'>{fechaDevolucion:dd/MM/yyyy}</span></p>
                                <p><strong>⏰ Días de Préstamo:</strong> {(fechaDevolucion - DateTime.Now).Days} días</p>
                            </div>
                            <p><strong>Recordatorio:</strong> Por favor devuelve el libro antes de la fecha indicada para evitar multas.</p>
                            <p>¡Disfruta tu lectura! 📚</p>
                        </div>
                        <div class='footer'>
                            <p>© 2025 Biblioteca CTH</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmail(email, asunto, cuerpo);
        }

        public async Task EnviarRecordatorioDevolucion(string email, string nombreUsuario, string nombreLibro, DateTime fechaDevolucion, int diasRestantes)
        {
            var asunto = $"⏰ Recordatorio: Devolución de '{nombreLibro}' en {diasRestantes} días";
            var cuerpo = $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #FF9800 0%, #FFB74D 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .warning-box {{ background: #FFF3E0; padding: 20px; border-left: 4px solid #FF9800; margin: 20px 0; border-radius: 5px; }}
                        .highlight {{ color: #FF9800; font-weight: bold; font-size: 20px; }}
                        .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 12px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>⏰ Recordatorio de Devolución</h1>
                        </div>
                        <div class='content'>
                            <h2>Hola, {nombreUsuario}</h2>
                            <p>Te recordamos que tienes un libro pendiente de devolución:</p>
                            <div class='warning-box'>
                                <p><strong>📖 Libro:</strong> {nombreLibro}</p>
                                <p><strong>📅 Fecha de Devolución:</strong> {fechaDevolucion:dd/MM/yyyy}</p>
                                <p><strong>⏳ Días Restantes:</strong> <span class='highlight'>{diasRestantes} días</span></p>
                            </div>
                            <p><strong>Importante:</strong> Recuerda devolver el libro a tiempo para evitar multas por retraso.</p>
                            <p>Si necesitas más tiempo, puedes renovar tu préstamo desde tu cuenta (sujeto a disponibilidad).</p>
                        </div>
                        <div class='footer'>
                            <p>© 2025 Biblioteca CTH</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmail(email, asunto, cuerpo);
        }

        public async Task EnviarNotificacionAtraso(string email, string nombreUsuario, string nombreLibro, int diasAtraso, decimal multa)
        {
            var asunto = $"🚨 Préstamo Atrasado - '{nombreLibro}'";
            var cuerpo = $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #F44336 0%, #EF5350 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .alert-box {{ background: #FFEBEE; padding: 20px; border-left: 4px solid #F44336; margin: 20px 0; border-radius: 5px; }}
                        .multa {{ color: #F44336; font-weight: bold; font-size: 24px; }}
                        .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 12px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>🚨 Préstamo Atrasado</h1>
                        </div>
                        <div class='content'>
                            <h2>Hola, {nombreUsuario}</h2>
                            <p><strong>Tu préstamo está atrasado.</strong> Por favor, devuelve el libro lo antes posible.</p>
                            <div class='alert-box'>
                                <p><strong>📖 Libro:</strong> {nombreLibro}</p>
                                <p><strong>⏰ Días de Atraso:</strong> {diasAtraso} días</p>
                                <p><strong>💰 Multa Acumulada:</strong> <span class='multa'>${multa:F2}</span></p>
                            </div>
                            <p><strong>Acción Requerida:</strong></p>
                            <ul>
                                <li>Devuelve el libro a la biblioteca</li>
                                <li>Paga la multa acumulada</li>
                            </ul>
                            <p>La multa seguirá acumulándose hasta que se devuelva el libro.</p>
                        </div>
                        <div class='footer'>
                            <p>© 2025 Biblioteca CTH</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmail(email, asunto, cuerpo);
        }

        public async Task EnviarNotificacionReservaDisponible(string email, string nombreUsuario, string nombreLibro, DateTime fechaExpiracion)
        {
            var asunto = $"🎉 Tu reserva está lista: '{nombreLibro}'";
            var cuerpo = $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #9C27B0 0%, #BA68C8 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .success-box {{ background: #F3E5F5; padding: 20px; border-left: 4px solid #9C27B0; margin: 20px 0; border-radius: 5px; }}
                        .highlight {{ color: #9C27B0; font-weight: bold; font-size: 18px; }}
                        .button {{ display: inline-block; padding: 12px 30px; background: #9C27B0; color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
                        .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 12px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>🎉 ¡Tu Reserva Está Lista!</h1>
                        </div>
                        <div class='content'>
                            <h2>Hola, {nombreUsuario}</h2>
                            <p>¡Buenas noticias! El libro que reservaste ya está disponible para ti:</p>
                            <div class='success-box'>
                                <p><strong>📖 Libro:</strong> {nombreLibro}</p>
                                <p><strong>⏰ Fecha Límite de Recogida:</strong> <span class='highlight'>{fechaExpiracion:dd/MM/yyyy}</span></p>
                            </div>
                            <p><strong>Importante:</strong></p>
                            <ul>
                                <li>Tienes hasta el {fechaExpiracion:dd/MM/yyyy} para recoger el libro</li>
                                <li>Si no lo recoges a tiempo, la reserva se cancelará automáticamente</li>
                                <li>El libro pasará a la siguiente persona en la cola de espera</li>
                            </ul>
                            <div style='text-align: center;'>
                                <a href='https://tudominio.com/reservas' class='button'>Ver Mis Reservas</a>
                            </div>
                        </div>
                        <div class='footer'>
                            <p>© 2025 Biblioteca CTH</p>
                        </div>
                    </div>
                </body>
                </html>";

            await EnviarEmail(email, asunto, cuerpo);
        }
        public async Task EnviarNotificacionPrestamo(string email, string nombreUsuario, Prestamo prestamo, Libro? libro)
        {
            // Extraer la información necesaria de los objetos Prestamo y Libro
            var nombreLibro = libro?.Nombre ?? "Libro Desconocido";
            var fechaDevolucion = prestamo.FechaDevolucionEsperada;

            var asunto = "Confirmación de Préstamo - Biblioteca CTH";
            var cuerpo = $@"
        <html>
        <head>
            <style>
                body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                .header {{ background: linear-gradient(135deg, #4CAF50 0%, #81C784 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                .info-box {{ background: white; padding: 20px; border-left: 4px solid #4CAF50; margin: 20px 0; border-radius: 5px; }}
                .highlight {{ color: #1976D2; font-weight: bold; font-size: 18px; }}
                .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 12px; }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h1>✅ Préstamo Confirmado</h1>
                </div>
                <div class='content'>
                    <h2>Hola, {nombreUsuario}</h2>
                    <p>Tu préstamo ha sido registrado exitosamente:</p>
                    <div class='info-box'>
                        <p><strong>📖 Libro:</strong> {nombreLibro}</p>
                        <p><strong>📅 Fecha de Devolución:</strong> <span class='highlight'>{fechaDevolucion:dd/MM/yyyy}</span></p>
                        <p><strong>⏰ Días de Préstamo:</strong> {(fechaDevolucion - DateTime.Now).Days} días</p>
                    </div>
                    <p><strong>Recordatorio:</strong> Por favor devuelve el libro antes de la fecha indicada para evitar multas.</p>
                    <p>¡Disfruta tu lectura! 📚</p>
                </div>
                <div class='footer'>
                    <p>© 2025 Biblioteca CTH</p>
                </div>
            </div>
        </body>
        </html>";

            await EnviarEmail(email, asunto, cuerpo);
        }
    }
}