using RabbitMQ.Client;

namespace SubmissionSystem.Shared.Messaging;

/// <summary>
/// Cấu hình kết nối và tên các queue RabbitMQ dùng chung giữa các service.
/// </summary>
public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string GradingRequestQueue { get; set; } = "grading.requests";
    public string GradingCompletedQueue { get; set; } = "grading.completed";

    public ConnectionFactory CreateConnectionFactory() => new()
    {
        HostName = HostName,
        Port = Port,
        UserName = UserName,
        Password = Password,
        VirtualHost = VirtualHost
    };
}
